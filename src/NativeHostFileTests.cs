using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace MouseBattery {
internal static class NativeHostFileTests {
    static void Check(bool condition,string name) {
        if(!condition) throw new InvalidOperationException("FAIL "+name);
        Console.WriteLine("PASS "+name);
    }
    static string Hash(byte[] bytes) {
        using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
    }
    static bool Same(byte[] a,byte[] b) {
        if(a.Length!=b.Length) return false;
        for(int i=0;i<a.Length;i++) if(a[i]!=b[i]) return false;
        return true;
    }
    static string ComponentPath(string directory) { return Path.Combine(directory,"MouseBattery.Native.dll"); }

    [STAThread] static int Main(string[] args) {
        string root=Path.Combine(args[0],Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        byte[] expected=Encoding.ASCII.GetBytes("complete native component payload");
        byte[] damaged=Encoding.ASCII.GetBytes("partial payload");
        string hash=Hash(expected);

        string missing=Path.Combine(root,"missing");
        Directory.CreateDirectory(missing);
        string created=NativeHost.EnsureNativeComponentFile(missing,hash,expected);
        Check(created==ComponentPath(missing) && Same(File.ReadAllBytes(created),expected),"missing component is written and verified");
        Check(!File.Exists(created+".partial"),"verified staging file is promoted");
        Check(NativeHost.EnsureNativeComponentFile(missing,hash,expected)==created,"valid component is reused");

        string partial=Path.Combine(root,"partial");
        Directory.CreateDirectory(partial);
        string partialPath=ComponentPath(partial)+".partial";
        File.WriteAllBytes(partialPath,damaged);
        string recoveredPartial=NativeHost.EnsureNativeComponentFile(partial,hash,expected);
        Check(Same(File.ReadAllBytes(recoveredPartial),expected) && !File.Exists(partialPath),"interrupted staging file is rewritten");

        string corrupt=Path.Combine(root,"corrupt");
        Directory.CreateDirectory(corrupt);
        File.WriteAllBytes(ComponentPath(corrupt),damaged);
        string recovered=NativeHost.EnsureNativeComponentFile(corrupt,hash,expected);
        string fallback=Path.Combine(corrupt,"MouseBattery.Native.recovered.dll");
        Check(recovered==fallback && Same(File.ReadAllBytes(recovered),expected),"corrupt component uses a verified recovery path");
        Check(Same(File.ReadAllBytes(ComponentPath(corrupt)),damaged),"corrupt original is preserved");
        Check(NativeHost.EnsureNativeComponentFile(corrupt,hash,expected)==recovered,"verified recovery component is reused");
        return 0;
    }
}
}
