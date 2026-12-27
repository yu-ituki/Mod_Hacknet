using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

bool restore = args.Contains("--restore", StringComparer.OrdinalIgnoreCase);
string? argPath = args.FirstOrDefault(a => !a.StartsWith("--"));

string? gameDir = ResolveGameDir(argPath);
if (gameDir == null)
{
    Console.Error.WriteLine("Hacknet.exe が見つかりませんでした。");
    Console.Error.WriteLine("Hacknet のインストールフォルダ（Hacknet.exe がある場所）に配置して実行するか、");
    Console.Error.WriteLine("引数にゲームフォルダのパスを指定してください。");
    return 1;
}

string exePath = Path.Combine(gameDir, "Hacknet.exe");
string bakPath = Path.Combine(gameDir, "Hacknet.exe.bak");
string runtimeDllPath = Path.Combine(gameDir, "HacknetTabComplete.dll");

if (restore)
{
    if (!File.Exists(bakPath))
    {
        Console.Error.WriteLine($"バックアップが見つかりません: {bakPath}");
        return 1;
    }
    File.Copy(bakPath, exePath, overwrite: true);
    File.Delete(bakPath);
    if (File.Exists(runtimeDllPath))
    {
        File.Delete(runtimeDllPath);
    }
    Console.WriteLine($"元の Hacknet.exe を復元しました: {exePath}");
    return 0;
}

if (!File.Exists(exePath))
{
    Console.Error.WriteLine($"Hacknet.exe が見つかりません: {exePath}");
    return 1;
}

if (!File.Exists(bakPath))
{
    File.Copy(exePath, bakPath, overwrite: false);
    Console.WriteLine($"バックアップを作成しました: {bakPath}");
}
else
{
    Console.WriteLine($"既存のバックアップを元ファイルとして使用します: {bakPath}");
}

// Extract embedded HacknetTabComplete.dll into the game folder
using (Stream? resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("HacknetTabComplete.dll"))
{
    if (resStream == null)
    {
        Console.Error.WriteLine("内蔵リソース HacknetTabComplete.dll が見つかりません。");
        return 1;
    }
    using var fs = new FileStream(runtimeDllPath, FileMode.Create, FileAccess.Write);
    resStream.CopyTo(fs);
}
Console.WriteLine($"配置しました: {runtimeDllPath}");

var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(gameDir);

var readerParams = new ReaderParameters
{
    AssemblyResolver = resolver,
    ReadWrite = false
};

string tempPath = exePath + ".patched.tmp";

try
{
    using (var helperAsm = AssemblyDefinition.ReadAssembly(runtimeDllPath))
    using (var asm = AssemblyDefinition.ReadAssembly(bakPath, readerParams))
    {
        var helperType = helperAsm.MainModule.GetType("HacknetTabComplete.TabCompleteHandler")
            ?? throw new Exception("Could not find HacknetTabComplete.TabCompleteHandler");
        var helperMethodDef = helperType.Methods.First(m => m.Name == "DoTabComplete");

        var module = asm.MainModule;
        var helperMethodRef = module.ImportReference(helperMethodDef);

        var terminalType = module.GetType("Hacknet.Terminal")
            ?? throw new Exception("Could not find Hacknet.Terminal");
        var tabMethod = terminalType.Methods.First(m => m.Name == "doTabComplete");

        var body = tabMethod.Body;
        body.Variables.Clear();
        body.ExceptionHandlers.Clear();
        body.Instructions.Clear();

        var il = body.GetILProcessor();
        il.Append(il.Create(OpCodes.Ldarg_0));
        il.Append(il.Create(OpCodes.Call, helperMethodRef));
        il.Append(il.Create(OpCodes.Ret));

        Console.WriteLine("Hacknet.Terminal.doTabComplete() をパッチしました");
        asm.Write(tempPath);
    }

    File.Copy(tempPath, exePath, overwrite: true);
    File.Delete(tempPath);
    Console.WriteLine($"パッチ適用が完了しました: {exePath}");
    return 0;
}
catch (Exception ex)
{
    if (File.Exists(tempPath))
    {
        try { File.Delete(tempPath); } catch { }
    }
    Console.Error.WriteLine($"エラーが発生しました: {ex.Message}");
    return 1;
}

static string? ResolveGameDir(string? argPath)
{
    var candidates = new List<string>();
    if (!string.IsNullOrWhiteSpace(argPath))
    {
        string trimmed = argPath.Trim().Trim('"');
        if (File.Exists(trimmed))
            candidates.Add(Path.GetDirectoryName(trimmed) ?? "");
        else
            candidates.Add(trimmed);
    }
    candidates.Add(AppContext.BaseDirectory);
    candidates.Add(Environment.CurrentDirectory);
    candidates.Add(@"C:\Program Files (x86)\Steam\steamapps\common\Hacknet");
    candidates.Add(@"C:\Program Files\Steam\steamapps\common\Hacknet");

    foreach (var dir in candidates)
    {
        if (!string.IsNullOrWhiteSpace(dir) &&
            (File.Exists(Path.Combine(dir, "Hacknet.exe")) || File.Exists(Path.Combine(dir, "Hacknet.exe.bak"))))
        {
            return dir;
        }
    }
    return null;
}
