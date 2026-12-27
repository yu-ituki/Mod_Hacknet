using Mono.Cecil;
using Mono.Cecil.Cil;

bool restore = args.Contains("--restore", StringComparer.OrdinalIgnoreCase);
string? argPath = args.FirstOrDefault(a => !a.StartsWith("--"));

string? gameDir = ResolveGameDir(argPath);
if (gameDir == null)
{
    Console.Error.WriteLine("FNA.dll が見つかりませんでした。");
    Console.Error.WriteLine("Hacknet のインストールフォルダ（Hacknet.exe / FNA.dll がある場所）に配置して実行するか、");
    Console.Error.WriteLine("引数にゲームフォルダのパスを指定してください。");
    return 1;
}

string fnaPath = Path.Combine(gameDir, "FNA.dll");
string bakPath = Path.Combine(gameDir, "FNA.dll.bak");

if (restore)
{
    if (!File.Exists(bakPath))
    {
        Console.Error.WriteLine($"バックアップが見つかりません: {bakPath}");
        return 1;
    }
    File.Copy(bakPath, fnaPath, overwrite: true);
    File.Delete(bakPath);
    Console.WriteLine($"元の FNA.dll を復元しました: {fnaPath}");
    return 0;
}

if (!File.Exists(fnaPath))
{
    Console.Error.WriteLine($"FNA.dll が見つかりません: {fnaPath}");
    return 1;
}

if (!File.Exists(bakPath))
{
    File.Copy(fnaPath, bakPath, overwrite: false);
    Console.WriteLine($"バックアップを作成しました: {bakPath}");
}
else
{
    Console.WriteLine($"既存のバックアップを元ファイルとして使用します: {bakPath}");
}

var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(gameDir);

var readerParams = new ReaderParameters
{
    AssemblyResolver = resolver,
    ReadWrite = false
};

string tempPath = fnaPath + ".patched.tmp";

try
{
    using (var asm = AssemblyDefinition.ReadAssembly(bakPath, readerParams))
    {
        var module = asm.MainModule;
        var platformType = module.GetType("Microsoft.Xna.Framework.SDL2_FNAPlatform")
            ?? throw new Exception("Could not find Microsoft.Xna.Framework.SDL2_FNAPlatform");
        var sdlType = module.GetType("SDL2.SDL")
            ?? throw new Exception("Could not find SDL2.SDL");
        var sdlRectType = sdlType.NestedTypes.FirstOrDefault(t => t.Name == "SDL_Rect")
            ?? throw new Exception("Could not find SDL2.SDL+SDL_Rect");

        var setHintMethod = sdlType.Methods.First(m =>
            m.Name == "SDL_SetHint" &&
            m.Parameters.Count == 2 &&
            m.Parameters[0].ParameterType.FullName == "System.String" &&
            m.Parameters[1].ParameterType.FullName == "System.String");
        var setBorderedMethod = sdlType.Methods.First(m => m.Name == "SDL_SetWindowBordered");
        var getDisplayBoundsMethod = sdlType.Methods.First(m => m.Name == "SDL_GetDisplayBounds");
        var setWindowSizeMethod = sdlType.Methods.First(m => m.Name == "SDL_SetWindowSize");
        var setWindowPosMethod = sdlType.Methods.First(m => m.Name == "SDL_SetWindowPosition");

        var rectX = sdlRectType.Fields.First(f => f.Name == "x");
        var rectY = sdlRectType.Fields.First(f => f.Name == "y");
        var rectW = sdlRectType.Fields.First(f => f.Name == "w");
        var rectH = sdlRectType.Fields.First(f => f.Name == "h");

        // Patch 1: ProgramInit() -> SDL_SetHint("SDL_VIDEO_MINIMIZE_ON_FOCUS_LOSS", "0")
        var programInit = platformType.Methods.First(m => m.Name == "ProgramInit");
        {
            var il = programInit.Body.GetILProcessor();
            var setMainReadyCall = programInit.Body.Instructions.First(i =>
                i.OpCode == OpCodes.Call &&
                i.Operand is MethodReference mr &&
                mr.Name == "SDL_SetMainReady");

            il.InsertAfter(setMainReadyCall, il.Create(OpCodes.Pop));
            il.InsertAfter(setMainReadyCall, il.Create(OpCodes.Call, setHintMethod));
            il.InsertAfter(setMainReadyCall, il.Create(OpCodes.Ldstr, "0"));
            il.InsertAfter(setMainReadyCall, il.Create(OpCodes.Ldstr, "SDL_VIDEO_MINIMIZE_ON_FOCUS_LOSS"));
            Console.WriteLine("[1/3] ProgramInit: SDL_VIDEO_MINIMIZE_ON_FOCUS_LOSS=0 を設定");
        }

        // Patch 2: RunLoop(Game) -> never toggle SDL_SetWindowFullscreen on focus lost/gained
        var runLoop = platformType.Methods.First(m => m.Name == "RunLoop");
        {
            var instrs = runLoop.Body.Instructions;
            int macHintIdx = -1;
            for (int i = 0; i < instrs.Count; i++)
            {
                if (instrs[i].OpCode == OpCodes.Ldstr && (string)instrs[i].Operand == "SDL_VIDEO_MAC_FULLSCREEN_SPACES")
                {
                    macHintIdx = i;
                    break;
                }
            }
            if (macHintIdx < 0)
                throw new Exception("Could not find SDL_VIDEO_MAC_FULLSCREEN_SPACES in RunLoop");

            bool patched = false;
            for (int i = macHintIdx; i < Math.Min(macHintIdx + 30, instrs.Count - 1); i++)
            {
                if (instrs[i].OpCode == OpCodes.Ldc_I4_0 && IsStloc(instrs[i + 1]))
                {
                    instrs[i].OpCode = OpCodes.Ldc_I4_1;
                    patched = true;
                    Console.WriteLine("[2/3] RunLoop: フォーカス喪失/復帰時のフルスクリーン切替を無効化");
                    break;
                }
            }
            if (!patched)
                throw new Exception("Could not locate else-branch flag = false in RunLoop");
        }

        // Patch 3: ApplyWindowChanges() -> replace SDL_SetWindowFullscreen(window, 4097u)
        // with true borderless windowed mode (bounds.w x (bounds.h + 1)) to avoid Windows OpenGL exclusive fullscreen hijack
        var applyMethod = platformType.Methods.First(m => m.Name == "ApplyWindowChanges");
        {
            var body = applyMethod.Body;
            var il = body.GetILProcessor();
            var instrs = body.Instructions;

            var centeredCall = instrs.First(i =>
                i.OpCode == OpCodes.Call &&
                i.Operand is MethodReference mr &&
                mr.Name == "SDL_WINDOWPOS_CENTERED_DISPLAY");
            var loadDisplayIdxInstr = centeredCall.Previous
                ?? throw new Exception("Could not find displayIndex load before SDL_WINDOWPOS_CENTERED_DISPLAY");

            Instruction? fsCall = null;
            for (int i = instrs.Count - 1; i >= 2; i--)
            {
                if (instrs[i].OpCode == OpCodes.Call &&
                    instrs[i].Operand is MethodReference mr &&
                    mr.Name == "SDL_SetWindowFullscreen" &&
                    instrs[i - 1].OpCode == OpCodes.Ldc_I4 &&
                    (int)instrs[i - 1].Operand == 4097)
                {
                    fsCall = instrs[i];
                    break;
                }
            }
            if (fsCall == null)
                throw new Exception("Could not find SDL_SetWindowFullscreen(window, 4097u) in ApplyWindowChanges");

            // Restore window border when switching to windowed mode
            var setSizeInWindowed = instrs.First(i =>
                i.OpCode == OpCodes.Call &&
                i.Operand is MethodReference mr &&
                mr.Name == "SDL_SetWindowSize");
            il.InsertAfter(setSizeInWindowed, il.Create(OpCodes.Call, setBorderedMethod));
            il.InsertAfter(setSizeInWindowed, il.Create(OpCodes.Ldc_I4_1));
            il.InsertAfter(setSizeInWindowed, il.Create(OpCodes.Ldarg_0));

            var boundsVar = new VariableDefinition(sdlRectType);
            body.Variables.Add(boundsVar);

            var load4097 = fsCall.Previous;
            load4097.OpCode = OpCodes.Ldc_I4_0;
            load4097.Operand = null;

            var anchor = fsCall.Next;
            if (anchor == null || anchor.OpCode != OpCodes.Pop)
                throw new Exception($"Expected Pop after SDL_SetWindowFullscreen, got {anchor?.OpCode}");

            var newInstrs = new List<Instruction>
            {
                // SDL_SetWindowBordered(window, SDL_FALSE)
                il.Create(OpCodes.Ldarg_0),
                il.Create(OpCodes.Ldc_I4_0),
                il.Create(OpCodes.Call, setBorderedMethod),

                // SDL_GetDisplayBounds(displayIndex, out bounds); pop
                CloneLoadLocal(il, loadDisplayIdxInstr),
                il.Create(OpCodes.Ldloca, boundsVar),
                il.Create(OpCodes.Call, getDisplayBoundsMethod),
                il.Create(OpCodes.Pop),

                // SDL_SetWindowSize(window, bounds.w, bounds.h + 1)
                il.Create(OpCodes.Ldarg_0),
                il.Create(OpCodes.Ldloca, boundsVar),
                il.Create(OpCodes.Ldfld, rectW),
                il.Create(OpCodes.Ldloca, boundsVar),
                il.Create(OpCodes.Ldfld, rectH),
                il.Create(OpCodes.Ldc_I4_1),
                il.Create(OpCodes.Add),
                il.Create(OpCodes.Call, setWindowSizeMethod),

                // SDL_SetWindowPosition(window, bounds.x, bounds.y)
                il.Create(OpCodes.Ldarg_0),
                il.Create(OpCodes.Ldloca, boundsVar),
                il.Create(OpCodes.Ldfld, rectX),
                il.Create(OpCodes.Ldloca, boundsVar),
                il.Create(OpCodes.Ldfld, rectY),
                il.Create(OpCodes.Call, setWindowPosMethod),
            };

            var cursor = anchor;
            foreach (var ni in newInstrs)
            {
                il.InsertAfter(cursor, ni);
                cursor = ni;
            }

            Console.WriteLine("[3/3] ApplyWindowChanges: 枠なし全画面ウィンドウ（bounds.w x (bounds.h + 1)）へ置換");
        }

        asm.Write(tempPath);
    }

    File.Copy(tempPath, fnaPath, overwrite: true);
    File.Delete(tempPath);
    Console.WriteLine($"パッチ適用が完了しました: {fnaPath}");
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
            (File.Exists(Path.Combine(dir, "FNA.dll")) || File.Exists(Path.Combine(dir, "FNA.dll.bak"))))
        {
            return dir;
        }
    }
    return null;
}

static bool IsStloc(Instruction instr) =>
    instr.OpCode == OpCodes.Stloc ||
    instr.OpCode == OpCodes.Stloc_S ||
    instr.OpCode == OpCodes.Stloc_0 ||
    instr.OpCode == OpCodes.Stloc_1 ||
    instr.OpCode == OpCodes.Stloc_2 ||
    instr.OpCode == OpCodes.Stloc_3;

static Instruction CloneLoadLocal(ILProcessor il, Instruction src)
{
    if (src.Operand is VariableDefinition vd)
        return il.Create(OpCodes.Ldloc, vd);
    return il.Create(src.OpCode);
}
