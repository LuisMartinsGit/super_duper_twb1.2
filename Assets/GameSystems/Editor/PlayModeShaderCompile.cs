// PlayModeShaderCompile.cs
// In Play mode the editor compiles a shader variant BEFORE it draws with it.
//
// By default the editor compiles variants in the background and, until one is
// ready, draws the mesh with a flat light-blue stand-in. In a match that showed
// as blue buildings on their first frame and blue squares flashing over them
// (a flame card or a flag drawn without its own vertex shader is a square).
// It also made the loading screen's warm-up (BuildingPrefabPrewarm) worthless
// in the editor: its off-screen render only STARTED the compiles.
//
// A player build has no stand-in: it compiles on first use, which is what the
// warm-up moves into the loading screen. With this, the editor behaves the same.
//
// Edit mode keeps the background compile, so the Scene view stays responsive.
// Editor-only by assembly.

using UnityEditor;

namespace TheWaningBorder.EditorTools
{
    [InitializeOnLoad]
    public static class PlayModeShaderCompile
    {
        static PlayModeShaderCompile()
        {
            EditorApplication.playModeStateChanged -= Changed;
            EditorApplication.playModeStateChanged += Changed;
            // The domain reloads on the way into Play mode, after ExitingEditMode.
            if (EditorApplication.isPlayingOrWillChangePlaymode) ShaderUtil.allowAsyncCompilation = false;
        }

        private static void Changed(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode || change == PlayModeStateChange.EnteredPlayMode)
                ShaderUtil.allowAsyncCompilation = false;
            else if (change == PlayModeStateChange.EnteredEditMode)
                ShaderUtil.allowAsyncCompilation = EditorSettings.asyncShaderCompilation;
        }
    }
}
