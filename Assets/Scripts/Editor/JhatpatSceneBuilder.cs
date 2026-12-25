#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;

namespace Jhatpat.Editor
{
    public static class JhatpatSceneBuilder
    {
        [MenuItem("Jhatpat Rush/Setup Project & Build Scene")]
        public static string BuildAll()
        {
            // 1. Import TMP Essentials non-interactively if missing
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh();
            }

            // 2. Configure texture import settings cleanly
            ConfigureTextures();

            // 3. Build TMP SDF Font Assets for Bangers & Chakra Petch in Assets/Resources/Fonts/
            BuildTmpFont("Assets/Fonts/Bangers-Regular.ttf", "Assets/Resources/Fonts/BangersSDF.asset", 64);
            BuildTmpFont("Assets/Fonts/ChakraPetch-SemiBold.ttf", "Assets/Resources/Fonts/ChakraSemiBoldSDF.asset", 48);
            BuildTmpFont("Assets/Fonts/ChakraPetch-Bold.ttf", "Assets/Resources/Fonts/ChakraBoldSDF.asset", 48);

            // 4. Create saved URP VolumeProfile (Neutral Tonemapping + Bloom)
            Directory.CreateDirectory("Assets/Settings");
            const string profPath = "Assets/Settings/JhatpatVolumeProfile.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath) != null)
                AssetDatabase.DeleteAsset(profPath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profPath);

            var tm = profile.Add<Tonemapping>(true);
            tm.mode.overrideState = true;
            tm.mode.value = TonemappingMode.Neutral;
            AssetDatabase.AddObjectToAsset(tm, profile);

            var bl = profile.Add<Bloom>(true);
            bl.threshold.overrideState = true; bl.threshold.value = 0.82f;
            bl.intensity.overrideState = true; bl.intensity.value = 0.42f;
            bl.scatter.overrideState = true;   bl.scatter.value = 0.55f;
            AssetDatabase.AddObjectToAsset(bl, profile);

            EditorUtility.SetDirty(tm);
            EditorUtility.SetDirty(bl);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            // 5. Ensure all custom Jhatpat shaders stay included in player builds via Always Included Shaders
            EnsureAlwaysIncludedShaders();

            // 6. Set Project metadata & highest desktop quality tier
            PlayerSettings.productName = "Jhatpat Rush";
            PlayerSettings.companyName = "Emperor Smart Solutions";
            string[] qNames = QualitySettings.names;
            if (qNames != null && qNames.Length > 0)
                QualitySettings.SetQualityLevel(qNames.Length - 1, true);

            // 7. Create authoritative JhatpatRush scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Race Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 1600f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = JhatpatMath.HexSrgb("#150b33");
            camGo.AddComponent<AudioListener>();
            var uacd = camGo.AddComponent<UniversalAdditionalCameraData>();
            uacd.renderPostProcessing = true;
            uacd.volumeLayerMask = -1;

            // Global Post-Processing Volume
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;

            // EventSystem with New Input System module (activeInputHandler == 1)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Game Root
            var rootGo = new GameObject("JhatpatGameRoot");
            var audioSynth = rootGo.AddComponent<JhatpatAudioSynth>();
            var mediaPack = rootGo.AddComponent<JhatpatMediaPackLoader>();
            var uiCtrl = rootGo.AddComponent<JhatpatUIController>();
            var gameCtrl = rootGo.AddComponent<JhatpatGameController>();
            gameCtrl.MainCamera = cam;
            gameCtrl.GlobalVolume = vol;
            gameCtrl.AudioSynth = audioSynth;
            gameCtrl.MediaPack = mediaPack;
            gameCtrl.UI = uiCtrl;

            Directory.CreateDirectory("Assets/Scenes");
            const string scenePath = "Assets/Scenes/JhatpatRush.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"JhatpatRush scene built cleanly at {scenePath} (Quality={QualitySettings.names[QualitySettings.GetQualityLevel()]})";
        }

        private static void ConfigureTextures()
        {
            string texDir = "Assets/Resources/Textures";
            if (!Directory.Exists(texDir)) return;

            foreach (string file in Directory.GetFiles(texDir, "*.png"))
            {
                string assetPath = file.Replace('\\', '/');
                var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp == null) continue;

                string fn = Path.GetFileNameWithoutExtension(assetPath);
                bool changed = false;

                if (imp.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    changed = true;
                }
                if (imp.maxTextureSize < 2048) { imp.maxTextureSize = 2048; changed = true; }

                bool isRepeat = fn.StartsWith("facade_") || fn.StartsWith("skyline_");
                var targetWrap = isRepeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if (imp.wrapMode != targetWrap) { imp.wrapMode = targetWrap; changed = true; }

                bool isUi = fn.StartsWith("ui_") || fn.StartsWith("icon_") || fn.StartsWith("fx_");
                if (isUi && imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }

                if (fn == "atlas" || fn.StartsWith("facade_"))
                {
                    if (imp.anisoLevel < 8) { imp.anisoLevel = 8; changed = true; }
                }

                if (changed) imp.SaveAndReimport();
            }
        }

        private static void BuildTmpFont(string ttfPath, string outPath, int samplingSize)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            var srcFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (srcFont == null)
            {
                Debug.LogError($"[JhatpatSceneBuilder] Source font not found: {ttfPath}");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath) != null)
                AssetDatabase.DeleteAsset(outPath);

            // Create Dynamic SDF TMP FontAsset so all ASCII + Rupee (₹) + arrows (◀ ▶ · −) render cleanly!
            var fontAsset = TMP_FontAsset.CreateFontAsset(srcFont, samplingSize, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fontAsset.name = Path.GetFileNameWithoutExtension(outPath);

            // Pre-populate standard ASCII + game symbols (₹ · − ◀ ▶)
            fontAsset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~₹·−◀▶…’");
            var defFallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (defFallback != null)
            {
                fontAsset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { defFallback };
            }

            AssetDatabase.CreateAsset(fontAsset, outPath);
            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = fontAsset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureAlwaysIncludedShaders()
        {
            string[] shaderNames = {
                "Jhatpat/Road", "Jhatpat/Sky", "Jhatpat/Solid", "Jhatpat/Actor",
                "Jhatpat/Glow", "Jhatpat/Sign", "Jhatpat/Ghost", "Jhatpat/Toon",
                "Jhatpat/Outline", "Jhatpat/PosterBg", "Jhatpat/Beam", "Jhatpat/Particle",
                "Jhatpat/UnlitAlpha", "Universal Render Pipeline/Unlit"
            };

            var gsObj = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var prop = gsObj.FindProperty("m_AlwaysIncludedShaders");
            foreach (string sn in shaderNames)
            {
                Shader sh = Shader.Find(sn);
                if (sh == null) continue;
                bool exists = false;
                for (int i = 0; i < prop.arraySize; i++)
                {
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue == sh) { exists = true; break; }
                }
                if (!exists)
                {
                    int idx = prop.arraySize;
                    prop.InsertArrayElementAtIndex(idx);
                    prop.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                }
            }
            gsObj.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
