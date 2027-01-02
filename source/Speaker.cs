using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Alfred {
    // Work with a private mono PCM buffer. Do not change Windows volume or mute state.
    internal static class Speaker {
        [StructLayout(LayoutKind.Sequential,Pack=2)]
        struct Format { public ushort tag,channels; public uint rate,average; public ushort align,bits,extra; }
        [StructLayout(LayoutKind.Sequential)]
        struct Header { public IntPtr data; public uint length,recorded; public UIntPtr user; public uint flags,loops; public IntPtr next;public UIntPtr reserved; }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct Caps {
            public ushort mid,pid;public uint driver;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;
            public uint formats; public ushort channels,reserved; public uint support;
        }
        [DllImport("winmm.dll")]static extern uint waveOutGetNumDevs();
        [DllImport("winmm.dll",CharSet=CharSet.Unicode,EntryPoint="waveOutGetDevCapsW")]
        static extern uint CapsFor(UIntPtr id,out Caps caps,uint size);
        internal static string[] Devices(){
            string[] names=new string[waveOutGetNumDevs()];
            for(uint i=0;i<names.Length;i++){
                Caps caps;
                names[i]=CapsFor(new UIntPtr(i),out caps,(uint)Marshal.SizeOf(typeof(Caps)))==0?caps.name:"";
            }
            return names;
        }
        static uint Device(string name){
            if(!String.IsNullOrEmpty(name)){
                int i=Array.IndexOf(Devices(),name);
                if(i>=0)return (uint)i;
            }
            return UInt32.MaxValue;
        }
        [DllImport("winmm.dll")]static extern uint waveOutOpen(out IntPtr h,uint device,ref Format f,IntPtr callback,UIntPtr instance,uint flags);
        [DllImport("winmm.dll")]static extern uint waveOutPrepareHeader(IntPtr h,IntPtr block,uint size);
        [DllImport("winmm.dll")]static extern uint waveOutWrite(IntPtr h,IntPtr block,uint size);
        [DllImport("winmm.dll")]static extern uint waveOutUnprepareHeader(IntPtr h,IntPtr block,uint size);
        [DllImport("winmm.dll")]static extern uint waveOutReset(IntPtr h);
        [DllImport("winmm.dll")]static extern uint waveOutClose(IntPtr h);
        static void Check(uint result){
            if(result!=0)throw new IOException("Windows audio error "+result+". Check the default output device and Volume Mixer.");
        }
        static int Chunk(byte[] wav,int id){
            for(int pos=12;pos<=wav.Length-8;){
                int length=BitConverter.ToInt32(wav,pos+4);
                if(length<0||length>wav.Length-pos-8)break;
                if(BitConverter.ToInt32(wav,pos)==id)return pos+8;
                pos+=8+length+(length&1);
            }
            throw new InvalidDataException("Missing voice WAV chunk.");
        }
        static int Data(byte[] wav,out int rate,out int count){
            int fmt=Chunk(wav,0x20746d66);
            if(BitConverter.ToInt32(wav,fmt-4)<16||BitConverter.ToInt16(wav,fmt)!=1||
               BitConverter.ToInt16(wav,fmt+2)!=1||BitConverter.ToInt16(wav,fmt+14)!=16)
                throw new InvalidDataException("Expected mono 16-bit PCM.");
            rate=BitConverter.ToInt32(wav,fmt+4);
            int data=Chunk(wav,0x61746164);
            count=BitConverter.ToInt32(wav,data-4)/2;
            if(rate<8000||rate>96000||count<2)throw new InvalidDataException("Empty or invalid speech.");
            return data;
        }
        internal static byte[] Prepare(byte[] wave,bool deep){
            int rate,n;int offset=Data(wave,out rate,out n);
            var a=new short[n];Buffer.BlockCopy(wave,offset,a,0,n*2);
            int first=0,last=n-1,peak=0;
            for(int i=0;i<n;i++)peak=Math.Max(peak,Math.Abs((int)a[i]));
            if(peak<8)throw new InvalidDataException("Empty voice signal. Try a different voice.");
            int edge=Math.Max(8,peak/300);
            while(first<last&&Math.Abs((int)a[first])<edge)first++;
            while(last>first&&Math.Abs((int)a[last])<edge)last--;
            first=Math.Max(0,first-rate/50);last=Math.Min(n-1,last+rate/14);
            double step=deep?0.89:1.0,gain=Math.Min(2.5,29200.0/peak);
            int samples=1+(int)((last-first)/step);
            byte[] output=new byte[44+samples*2];
            using(var writer=new BinaryWriter(new MemoryStream(output))){
                writer.Write(0x46464952);writer.Write(output.Length-8);writer.Write(0x45564157);writer.Write(0x20746d66);
                writer.Write(16);writer.Write(0x00010001);writer.Write(rate);writer.Write(rate*2);writer.Write(0x00100002);
                writer.Write(0x61746164);writer.Write(samples*2);
                for(int i=0;i<samples;i++){
                    double x=first+i*step;
                    int k=(int)x;
                    writer.Write((short)((a[k]+(a[Math.Min(last,k+1)]-a[k])*(x-k))*gain));
                }
            }
            return output;
        }
        internal static void Play(byte[] wav,CancellationToken token,Action started,string output=""){
            int rate,n;int data=Data(wav,out rate,out n);
            var format=new Format{tag=1,channels=1,rate=(uint)rate,average=(uint)rate*2,align=2,bits=16};
            uint size=(uint)Marshal.SizeOf(typeof(Header));
            IntPtr device,header=IntPtr.Zero;GCHandle pin=default(GCHandle);bool prepared=false;
            token.ThrowIfCancellationRequested();
            Check(waveOutOpen(out device,Device(output),ref format,IntPtr.Zero,UIntPtr.Zero,0));
            try{
                pin=GCHandle.Alloc(wav,GCHandleType.Pinned);
                var item=new Header{data=IntPtr.Add(pin.AddrOfPinnedObject(),data),length=(uint)n*2};
                header=Marshal.AllocHGlobal((int)size);Marshal.StructureToPtr(item,header,false);
                Check(waveOutPrepareHeader(device,header,size));prepared=true;
                token.ThrowIfCancellationRequested();
                Check(waveOutWrite(device,header,size));
                var clock=System.Diagnostics.Stopwatch.StartNew();started();
                int flags=Marshal.OffsetOf(typeof(Header),"flags").ToInt32();
                while((Marshal.ReadInt32(header,flags)&1)==0){
                    int pos=(int)(clock.Elapsed.TotalSeconds*rate),peak=0;
                    if(pos>n+3*rate)throw new TimeoutException("Output stalled. Check your Windows sound device.");
                    for(int i=pos;i<Math.Min(n,pos+500);i++)peak=Math.Max(peak,Math.Abs((int)BitConverter.ToInt16(wav,data+i*2)));
                    VoiceOutput.OutputLevel=Math.Min(100,peak/180);
                    if(token.WaitHandle.WaitOne(20))token.ThrowIfCancellationRequested();
                }
            }finally{
                VoiceOutput.OutputLevel=0;
                if(prepared){waveOutReset(device);waveOutUnprepareHeader(device,header,size);}
                waveOutClose(device);
                if(header!=IntPtr.Zero)Marshal.FreeHGlobal(header);
                if(pin.IsAllocated)pin.Free();
            }
        }
    }
}
