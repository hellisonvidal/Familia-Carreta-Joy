using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CarretaJoy.EditorTools
{
    /// <summary>
    /// Regras de importação: personagens, pessoas e animações como Humanoid usando o bind pose real
    /// de cada modelo (CreateFromThisModel), carreta/trânsito como modelos estáticos e texturas otimizadas.
    /// </summary>
    public class ImportRules : AssetPostprocessor
    {
        static bool IsChar(string p) => p.Contains("/Resources/Characters/") || p.Contains("/Resources/People/");
        static bool IsAnimAvatar(string p) => p.Contains("/AnimAvatars/");
        static bool IsAnim(string p) => p.Contains("/Resources/Animations/");
        static bool IsVehicle(string p) => p.Contains("/Resources/Vehicles/") || p.Contains("/Resources/Traffic/");

        static readonly string[] Loops = { "Idle", "Walk", "Run", "Danca_Gangnam", "Arthur_AndarCorrer" };
        // animações em pé/sentadas no chão: heightFromFeet garante pés exatamente em Y = 0 (nunca afundam nem flutuam)
        static readonly string[] GroundedClips = {
            "Idle", "Walk", "Run", "Sprint_Loop", "Passeio_Loop", "Danca_Gangnam", "Danca2_Loop",
            "Charleston_Loop", "Russa_Loop", "Salsa_Loop", "Acenar_Loop", "Chamar_Loop",
            "Conversa_Loop", "Agachado_Loop", "Sentado_Loop", "Moonwalk"
        };

        static readonly string[] LivresRig53 = {
            "Agachado_Loop", "Danca2_Loop", "PuloAr_Loop", "Rolamento", "Sprint_Loop"
        };
        static readonly string[] LivresRig65 = {
            "Conversa_Loop", "Passeio_Loop", "Sentado_Loop"
        };
        static readonly string[] LivresArm = {
            "Chamar_Loop", "Deslize_Fim", "Deslize_Inicio", "Deslize_Loop",
            "Escalar", "Ninja_Fim", "Ninja_Inicio", "Ninja_Loop"
        };

        /// <summary>
        /// Retorna o caminho do FBX de T-pose puro (com BindPose real e zero animação) correspondente
        /// à hierarquia da animação. Evita que o Unity gere um Avatar torto a partir do Frame 0
        /// (ex: Run.fbx começa com joelho esquerdo dobrado a -132,8° e tronco torcido em sprint!).
        /// </summary>
        public static string GetAnimSourceAvatarPath(string assetPath)
        {
            string fn = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            if (fn == "Run" || fn == "Walk")
                return "Assets/AnimAvatars/Mixamo_Armature_TPose.fbx";
            if (fn == "Jump" || fn == "Mortal" || fn == "Flip" || fn == "RunToFlip")
                return "Assets/Resources/Animations/Idle.fbx";
            if (fn == "Danca_Gangnam")
                return "Assets/AnimAvatars/Gangnam_TPose.fbx";
            if (assetPath.Contains("/Animations/Livres/"))
            {
                if (fn == "Agachado_Loop") return null; // Avatar próprio: o T-pose compartilhado inverteu o pé direito
                if (LivresRig53.Contains(fn)) return "Assets/AnimAvatars/Livres_Rig53_TPose.fbx";
                if (LivresRig65.Contains(fn)) return "Assets/AnimAvatars/Livres_Rig65_TPose.fbx";
                if (LivresArm.Contains(fn))   return "Assets/AnimAvatars/Livres_Arm_TPose.fbx";
            }
            return null;
        }

        void OnPreprocessModel()
        {
            var mi = (ModelImporter)assetImporter;
            if (IsChar(assetPath))
            {
                mi.animationType = ModelImporterAnimationType.Human;
                // Cada personagem e pessoa usa seu próprio bind pose real (Mixamo +Z em Characters/, Quaternius -Z em People/).
                // NÃO sobrescrever mi.humanDescription com rotações artificiais (ex: UpperLeg=identity),
                // pois divergir do bind pose da malha faz o Mecanim girar as pernas/pés em 180°!
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.sourceAvatar = null;
                mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importBlendShapes = false;
                mi.meshCompression = ModelImporterMeshCompression.Off;
                mi.optimizeGameObjects = false;
                mi.importNormals = ModelImporterNormals.Import;
                mi.importTangents = ModelImporterTangents.CalculateMikk;
                mi.isReadable = false;
                mi.skinWeights = ModelImporterSkinWeights.Standard;
            }
            else if (IsAnimAvatar(assetPath))
            {
                // FBXs de referência em T-pose pura (fora de Resources/ -> 0 bytes no APK) usados como sourceAvatar das animações
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.sourceAvatar = null;
                mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
            }
            else if (IsAnim(assetPath))
            {
                mi.animationType = ModelImporterAnimationType.Human;
                string refPath = GetAnimSourceAvatarPath(assetPath);
                Avatar refAv = !string.IsNullOrEmpty(refPath) ? AssetDatabase.LoadAssetAtPath<Avatar>(refPath) : null;
                if (refAv != null && refAv.isValid && refAv.isHuman)
                {
                    mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    mi.sourceAvatar = refAv;
                }
                else
                {
                    mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    mi.sourceAvatar = null;
                }
                mi.importAnimation = true;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.animationCompression = ModelImporterAnimationCompression.Optimal;
                mi.resampleCurves = true;
            }
            else if (assetPath.Contains("/Resources/Houses/"))
            {
                // casas: o jogo lê os vértices para juntar com o resto do quarteirão
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.isReadable = true;
                mi.meshCompression = ModelImporterMeshCompression.Off;
            }
            else if (IsVehicle(assetPath))
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.meshCompression = ModelImporterMeshCompression.Low;
                mi.importTangents = ModelImporterTangents.CalculateMikk;
                mi.isReadable = false;
            }
        }

        void OnPreprocessAnimation()
        {
            if (!IsAnim(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool loop = Loops.Contains(file) || file.EndsWith("_Loop");
            bool livre = assetPath.Contains("/Animations/Livres/") || assetPath.Contains("/Animations/CMU/");
            bool grounded = GroundedClips.Contains(file);
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = loop;
                c.loopPose = loop;
                c.lockRootRotation = true;
                c.keepOriginalOrientation = !livre;
                if (file == "Escalar")
                {
                    c.lockRootHeightY = false; c.keepOriginalPositionY = false; c.heightFromFeet = false;
                }
                else if (grounded)
                {
                    c.lockRootHeightY = true; c.keepOriginalPositionY = false; c.heightFromFeet = true;
                }
                else if (file == "PuloAr_Loop" || file == "Ninja_Loop")
                {
                    c.lockRootHeightY = true; c.keepOriginalPositionY = false; c.heightFromFeet = true;
                }
                else
                {
                    c.lockRootHeightY = true; c.keepOriginalPositionY = true; c.heightFromFeet = false;
                }
                c.lockRootPositionXZ = false; c.keepOriginalPositionXZ = false;
            }
            mi.clipAnimations = clips;
        }

        void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!IsAnim(assetPath) || clip == null) return;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            if (file != "Run" && file != "Walk" && file != "Sprint_Loop" && file != "Passeio_Loop") return;

            // Zera qualquer torção lateral residual (Twist In-Out / Foot In-Out) nas pernas e pés
            // durante corrida e caminhada, preservando 100% da flexão Front-Back, joelhos e tornozelos
            foreach (var b in AnimationUtility.GetCurveBindings(clip))
            {
                string n = b.propertyName;
                if (n == "Left Upper Leg Twist In-Out" || n == "Right Upper Leg Twist In-Out"
                 || n == "Left Lower Leg Twist In-Out" || n == "Right Lower Leg Twist In-Out"
                 || n == "Left Foot Twist In-Out"      || n == "Right Foot Twist In-Out"
                 || n == "Left Foot In-Out"            || n == "Right Foot In-Out")
                {
                    AnimationUtility.SetEditorCurve(clip, b, AnimationCurve.Constant(0f, clip.length, 0f));
                }
            }
        }

        void OnPreprocessAudio()
        {
            var ai = (AudioImporter)assetImporter;
            var st = ai.defaultSampleSettings;
            if (assetPath.Contains("/Resources/Music/"))
            {
                st.loadType = AudioClipLoadType.Streaming; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = 0.55f;
                ai.loadInBackground = true;
            }
            else if (assetPath.Contains("/Resources/Sounds/"))
            {
                st.loadType = AudioClipLoadType.DecompressOnLoad; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = 0.6f;
                ai.forceToMono = true;
            }
            else return;
            ai.defaultSampleSettings = st;
        }

        void OnPreprocessTexture()
        {
            if (assetPath.Contains("/Resources/Map/"))
            {
                var tm = (TextureImporter)assetImporter;
                tm.maxTextureSize = 4096; tm.mipmapEnabled = true; tm.wrapMode = TextureWrapMode.Clamp;
                tm.anisoLevel = 4; tm.npotScale = TextureImporterNPOTScale.None;
                tm.textureCompression = TextureImporterCompression.Compressed;
                var a = tm.GetPlatformTextureSettings("Android");
                a.overridden = true; a.maxTextureSize = 4096; a.format = TextureImporterFormat.ASTC_6x6;
                tm.SetPlatformTextureSettings(a);
                return;
            }
            if (assetPath.Contains("/Resources/Traffic/") || assetPath.Contains("/Resources/Houses/"))
            {
                var tt = (TextureImporter)assetImporter;
                tt.isReadable = true; tt.filterMode = FilterMode.Point; tt.mipmapEnabled = false; tt.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            if (!(IsChar(assetPath) || IsVehicle(assetPath))) return;
            var ti = (TextureImporter)assetImporter;
            ti.maxTextureSize = 2048;
            ti.anisoLevel = 8;
            ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            if (assetPath.EndsWith("_normal.png")) ti.textureType = TextureImporterType.NormalMap;
            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true; android.maxTextureSize = 2048;
            android.format = assetPath.EndsWith("_normal.png") ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_4x4;
            ti.SetPlatformTextureSettings(android);
        }
    }
}