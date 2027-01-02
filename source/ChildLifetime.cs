using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Alfred {
    // Only attach local model and speech workers launched by this process.
    // Closing the last job handle on process exit also covers unexpected exits.
    internal static class ChildLifetime {
        [StructLayout(LayoutKind.Sequential)]
        struct Basic {
            public long processTime,jobTime;
            public uint flags;
            public UIntPtr min,max;
            public uint count;
            public UIntPtr affinity;
            public uint priority,scheduling;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Limits {
            public Basic basic;
            public ulong read,write,other,bytesRead,bytesWritten,bytesOther;
            public UIntPtr processMemory,jobMemory,peakProcess,peakJob;
        }
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr CreateJobObject(IntPtr attrs,string name);
        [DllImport("kernel32.dll")]static extern bool SetInformationJobObject(IntPtr job,int info,ref Limits limits,uint size);
        [DllImport("kernel32.dll")]static extern bool AssignProcessToJobObject(IntPtr job,IntPtr child);
        [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
        static readonly IntPtr job=Create();
        static IntPtr Create(){
            var handle=CreateJobObject(IntPtr.Zero,null);
            if(handle==IntPtr.Zero)return handle;
            var limit=new Limits();limit.basic.flags=0x2000;
            if(SetInformationJobObject(handle,9,ref limit,(uint)Marshal.SizeOf(typeof(Limits))))return handle;
            CloseHandle(handle);return IntPtr.Zero;
        }
        public static bool Track(Process child){
            try{return job!=IntPtr.Zero&&AssignProcessToJobObject(job,child.Handle);}
            catch(InvalidOperationException){return false;}
        }
    }
}
