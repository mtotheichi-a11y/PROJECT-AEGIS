using System;
using System.IO;
using System.Diagnostics;
using System.Linq;

static class Starter
{
    const string Game = "Builds/Windows/PROJECT-AEGIS_CHARLIE.exe";
    static string root, editor;
    static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
    static void Unity(string method,string log,bool batch)
    {
        string path=Path.Combine(root,"Logs",log);
        string args=(batch ? "-batchmode -quit " : "")+"-projectPath \""+root+"\" -buildTarget StandaloneWindows64 -logFile \""+path+"\" -executeMethod "+method;
        using (var p=Process.Start(new ProcessStartInfo(editor,args){UseShellExecute=false}))
        {
            p.WaitForExit();
            Check(p.ExitCode==0 && File.Exists(path),"Unity abgebrochen. Log pruefen: "+path);
        }
    }
    static string Latest()
    {
        return Directory.Exists("Logs/AEGIS") ? Directory.GetDirectories("Logs/AEGIS").OrderByDescending(x=>x,StringComparer.Ordinal).FirstOrDefault() : null;
    }
    static void Review(string dir)
    {
        Check(dir!=null && File.Exists(Path.Combine(dir,"Fertig.txt")) &&
            !File.Exists(Path.Combine(dir,"Fehler.txt")) && Directory.GetFiles(dir,"*.png").Length==27 &&
            File.ReadAllText(Path.Combine(dir,"Test.txt")).Contains("Technischer Durchlauf OK"),
            "Grafiktest unvollstaendig. Siehe Logs/AEGIS und Logs/Editor.log.");
    }
    static void Run(string[] args)
    {
        root=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory).FullName.TrimEnd(Path.DirectorySeparatorChar);
        Directory.SetCurrentDirectory(root);
        Check(File.Exists("Assets/Scenes/DeadWorld.unity") && File.Exists("Packages/manifest.json") &&
              File.Exists("ProjectSettings/ProjectVersion.txt"),"Bitte die gesamte ZIP entpacken.");
        Console.WriteLine("PROJECT AEGIS   /   CHARLIE   /   Windows x64");
        Console.WriteLine("1  Import, Grafiktest und anschliessend optional Spiel bauen");
        Console.WriteLine("2  Nach erfolgreichem Grafiktest Spiel bauen");
        Console.WriteLine("3  Bereits gebautes Spiel starten");
        Console.WriteLine("Enter beendet den Starter.");
        var choice=Console.ReadLine();
        if (choice=="3") { Play(); return; }
        if (choice!="1" && choice!="2") return;
        editor=args.Length>0 ? Path.GetFullPath(args[0]) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Unity","Hub","Editor","6000.0.23f1","Editor","Unity.exe");
        Check(File.Exists(editor) && Path.GetFileName(editor).Equals("Unity.exe",StringComparison.OrdinalIgnoreCase),
            "Unity 6000.0.23f1 fehlt am Standardpfad. Die passende Unity.exe auf den Starter ziehen.");
        Directory.CreateDirectory("Logs");
        if (choice=="1")
        {
            Console.WriteLine("Import laeuft. Der erste Start kann mehrere Minuten dauern.");
            Unity("DeadWorld.AegisTools.Validate","Import.log",true);
            Check(File.ReadAllText("Logs/Import.log").Contains("Pflichtclips"),"Import nicht bestaetigt. Siehe Logs/Import.log.");
            string old=Latest();
            Console.WriteLine("URP-Einrichtung bestaetigen, Game-Tab sichtbar lassen. Nach Test Bilder pruefen, Szene speichern und Unity schliessen.");
            Unity("DeadWorld.AegisGraphicsTest.StartFromLauncher","Editor.log",false);
            Check(Latest()!=old,"Kein neuer Test. Bitte Logs/Editor.log pruefen.");
        }
        var dir=Latest();
        Review(dir);
        Console.WriteLine("27 Bilder in "+dir+". Sind sie in Ordnung und ist Unity geschlossen?");
        Console.WriteLine("JA eingeben, um den Windows-Build in Builds/Windows zu erstellen oder zu ersetzen.");
        if (Console.ReadLine()!="JA") return;
        Unity("DeadWorld.AegisTools.BuildWindows","Build.log",true);
        Check(File.ReadAllText("Logs/Build.log").Contains("AEGIS CHARLIE EXE gebaut"),"Build nicht bestaetigt. Siehe Logs/Build.log.");
        Console.WriteLine("Fertig: "+Game+"  Jetzt starten? JA eingeben.");
        if (Console.ReadLine()=="JA") Play();
    }
    static void Play()
    {
        Check(File.Exists(Game) && File.Exists("Builds/Windows/UnityPlayer.dll") &&
            Directory.Exists("Builds/Windows/PROJECT-AEGIS_CHARLIE_Data"),"Kein vollstaendiger Windows-Build vorhanden.");
        Process.Start(new ProcessStartInfo(Path.GetFullPath(Game)){UseShellExecute=false,WorkingDirectory=Path.GetFullPath("Builds/Windows")});
    }
    static int Main(string[] args)
    {
        try { Run(args); return 0; }
        catch (Exception e) { Console.Error.WriteLine(e.Message); Console.WriteLine("Enter zum Schliessen."); Console.ReadLine(); return 1; }
    }
}
