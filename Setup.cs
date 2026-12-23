using System;
using System.IO;
using System.Net;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Windows.Forms;
class Setup {
 [STAThread] static int Main(string[] args){
 bool test=args.Length==1&&args[0]=="--verify";
 string temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
 string root=test?temp:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Junkyard Garage");
 string folder=Path.Combine(root,"Build-DCEDEB3A");
 string exe=Path.Combine(folder,"Junkyard Garage.exe");
 try{
 if(!test&&MessageBox.Show("Install Junkyard Garage for Windows in "+folder+" and play?","Junkyard Garage",MessageBoxButtons.OKCancel)!=DialogResult.OK)return 0;
 Directory.CreateDirectory(temp);
 if(!File.Exists(exe)){
 string zip=Path.Combine(temp,"build.zip");
 Console.WriteLine("Downloading Junkyard Garage (61 MB)..."); ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12; using(var client=new WebClient()){using(var dest=File.Create(zip)){for(int i=0;i<11;i++){Console.WriteLine("Downloading part "+(i+1)+" of 11");byte[] bytes=null;for(int retry=0;retry<3;retry++){try{bytes=client.DownloadData("https://raw.githubusercontent.com/platinum831/junkyard-garage/07d21f4617d26c515458caa8fdb1d1bbe60c68ba/Windows/part"+i);break;}catch(WebException){if(retry==2)throw;System.Threading.Thread.Sleep(1500);}}dest.Write(bytes,0,bytes.Length);}}}
 using(var sha=SHA256.Create())using(var f=File.OpenRead(zip)){
 if(BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")!="DCEDEB3AA4B6B624C645B8ACBEF4550F84C2A24A27CA6A6BF77941643E14487F")throw new Exception("Download verification failed.");
 }
 Console.WriteLine("Verified. Installing...");
 Directory.CreateDirectory(root);
 string stage=Path.Combine(root,Guid.NewGuid().ToString());
 ZipFile.ExtractToDirectory(zip,stage);
 if(!File.Exists(Path.Combine(stage,"Junkyard Garage_Data","Managed","Assembly-CSharp.dll")))throw new Exception("Missing game files.");
 Directory.Move(stage,folder);
 }
 if(!File.Exists(exe))throw new Exception("Missing game.");
 if(test){Console.WriteLine("Verified game files: "+Directory.GetFiles(folder,"*",SearchOption.AllDirectories).Length);return 0;}
 Process.Start(new ProcessStartInfo(exe){WorkingDirectory=folder});return 0;
 }catch(Exception e){Console.WriteLine(e.Message);if(!test)MessageBox.Show(e.Message,"Setup failed");return 1;}
 finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}
 }
}