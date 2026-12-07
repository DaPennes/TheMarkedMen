Reference DLLs for a 1.7 build.
In RimWorld 1.7 the game DLLs live at the install root (the old
RimWorldWin64_Data\Managed\ folder was removed), so copy from:

    C:\Program Files (x86)\Steam\steamapps\common\RimWorld\

    Assembly-CSharp.dll, UnityStubs.dll, UnityEngine.dll,
    UnityEngine.CoreModule.dll, UnityEngine.IMGUIModule.dll,
    UnityEngine.TextRenderingModule.dll
    (+ RimWorld.dll if the build complains about missing types)

The csproj references every DLL in this folder automatically.
