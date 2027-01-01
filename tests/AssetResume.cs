using System;
using System.IO;
using System.Net;
using System.Threading;

namespace Alfred {
    // Link the real downloader into a throwaway directory, never the installed profile.
    static class Program {
        public static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
        public static readonly string Temp=Path.Combine(Root,"temp");
        static int Main(){
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            try{
                try{Assets.Install(0,Console.WriteLine,new CancellationToken(true));return 2;}
                catch(OperationCanceledException){Console.WriteLine("PASS cancelled before activation");}
                foreach(var mode in new[]{0,1,2}){
                    Assets.Install(mode,Console.WriteLine,CancellationToken.None);
                    Console.WriteLine("PASS download and verification "+mode);
                }
                if(!Assets.ModelReady||!File.Exists(Path.Combine(Root,@"engine\voice\piper\piper.exe")))return 3;
                foreach(var mode in new[]{0,1,2})Assets.Install(mode,delegate{throw new Exception("Unexpected second download");},CancellationToken.None);
                Console.WriteLine("PASS already installed and verified assets reused");
                return 0;
            }catch(Exception ex){Console.Error.WriteLine(ex.GetType().Name+" "+ex.Message);return 1;}
        }
    }
}
