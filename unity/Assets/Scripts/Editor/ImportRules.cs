using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CarretaJoy.EditorTools
{
    /// <summary>
    /// Regras de importação: meninos e animações como Humanoid (o Unity adapta qualquer animação
    /// Mixamo a qualquer corpo, sem deformar), carreta como modelo comum, texturas com qualidade.
    /// </summary>
    public class ImportRules : AssetPostprocessor
    {
        static bool IsChar(string p) => p.Contains("/Resources/Characters/") || p.Contains("/Resources/People/");
        static bool IsAnim(string p) => p.Contains("/Resources/Animations/");
        static bool IsVehicle(string p) => p.Contains("/Resources/Vehicles/") || p.Contains("/Resources/Traffic/");

        static readonly string[] Loops = { "Idle", "Walk", "Run", "Danca_Gangnam", "Arthur_AndarCorrer" };
        // animações em pé/sentadas no chão: heightFromFeet garante pés exatamente em Y = 0 (nunca afundam nem flutuam)
        static readonly string[] GroundedClips = {
            "Idle", "Walk", "Run", "Sprint_Loop", "Passeio_Loop", "Danca_Gangnam", "Danca2_Loop",
            "Charleston_Loop", "Russa_Loop", "Salsa_Loop", "Acenar_Loop", "Chamar_Loop",
            "Conversa_Loop", "Agachado_Loop", "Sentado_Loop", "Moonwalk"
        };

        // Mapeamento EXAUSTIVO de nomes de bones (Humanoid -> todas variações conhecidas)
        // Ordem: Humanoid padrão, Quaternius, Mixamo (mixamorig:), Unity, Blender, genéricas
        static readonly Dictionary<string, string[]> BoneAliases = new Dictionary<string, string[]>
        {
            { "Hips", new[] { "Hips", "hips", "pelvis", "Pelvis", "root", "Root", "mixamorig:Hips", "mixamorig:hips", "Bip01", "bip01", "Hip", "hip" } },
            { "Spine", new[] { "Spine", "spine", "Spine1", "spine1", "mixamorig:Spine", "mixamorig:Spine1", "Bip01_Spine", "bip01_spine", "Spine0", "spine0" } },
            { "Spine1", new[] { "Spine1", "spine1", "Spine2", "spine2", "Chest", "chest", "mixamorig:Spine1", "mixamorig:Spine2", "mixamorig:Chest", "Bip01_Spine1", "bip01_spine1", "Spine01", "spine01" } },
            { "Spine2", new[] { "Spine2", "spine2", "Spine3", "spine3", "UpperChest", "upperchest", "Neck", "neck", "mixamorig:Spine2", "mixamorig:UpperChest", "mixamorig:Neck", "Bip01_Spine2", "bip01_spine2", "Spine02", "spine02" } },
            { "Neck", new[] { "Neck", "neck", "Neck1", "neck1", "mixamorig:Neck", "mixamorig:Neck1", "Bip01_Neck", "bip01_neck" } },
            { "Head", new[] { "Head", "head", "Head1", "head1", "mixamorig:Head", "mixamorig:Head1", "Bip01_Head", "bip01_head" } },
            { "LeftShoulder", new[] { "LeftShoulder", "leftshoulder", "L_Shoulder", "l_shoulder", "L_Clavicle", "l_clavicle", "Clavicle_L", "clavicle_l", "mixamorig:LeftShoulder", "mixamorig:LeftClavicle", "Bip01_L_Clavicle", "bip01_l_clavicle", "LeftClavicle", "leftclavicle" } },
            { "LeftArm", new[] { "LeftArm", "leftarm", "L_UpperArm", "l_upperarm", "LeftUpArm", "leftuparm", "mixamorig:LeftArm", "mixamorig:LeftUpperArm", "Bip01_L_UpperArm", "bip01_l_upperarm", "L_Arm", "l_arm" } },
            { "LeftForeArm", new[] { "LeftForeArm", "leftforearm", "L_Forearm", "l_forearm", "L_LowerArm", "l_lowerarm", "mixamorig:LeftForeArm", "mixamorig:LeftLowerArm", "Bip01_L_Forearm", "bip01_l_forearm", "L_Forearm", "l_forearm" } },
            { "LeftHand", new[] { "LeftHand", "lefthand", "L_Hand", "l_hand", "L_Wrist", "l_wrist", "mixamorig:LeftHand", "mixamorig:LeftWrist", "Bip01_L_Hand", "bip01_l_hand", "LeftWrist", "leftwrist" } },
            { "RightShoulder", new[] { "RightShoulder", "rightshoulder", "R_Shoulder", "r_shoulder", "R_Clavicle", "r_clavicle", "Clavicle_R", "clavicle_r", "mixamorig:RightShoulder", "mixamorig:RightClavicle", "Bip01_R_Clavicle", "bip01_r_clavicle", "RightClavicle", "rightclavicle" } },
            { "RightArm", new[] { "RightArm", "rightarm", "R_UpperArm", "r_upperarm", "RightUpArm", "rightuparm", "mixamorig:RightArm", "mixamorig:RightUpperArm", "Bip01_R_UpperArm", "bip01_r_upperarm", "R_Arm", "r_arm" } },
            { "RightForeArm", new[] { "RightForeArm", "rightforearm", "R_Forearm", "r_forearm", "R_LowerArm", "r_lowerarm", "mixamorig:RightForeArm", "mixamorig:RightLowerArm", "Bip01_R_Forearm", "bip01_r_forearm", "R_Forearm", "r_forearm" } },
            { "RightHand", new[] { "RightHand", "righthand", "R_Hand", "r_hand", "R_Wrist", "r_wrist", "mixamorig:RightHand", "mixamorig:RightWrist", "Bip01_R_Hand", "bip01_r_hand", "RightWrist", "rightwrist" } },
            { "LeftUpLeg", new[] { "LeftUpLeg", "leftupleg", "L_Thigh", "l_thigh", "L_UpperLeg", "l_upperleg", "LeftThigh", "leftthigh", "mixamorig:LeftUpLeg", "mixamorig:LeftThigh", "Bip01_L_Thigh", "bip01_l_thigh", "L_Thigh", "l_thigh" } },
            { "LeftLeg", new[] { "LeftLeg", "leftleg", "L_Calf", "l_calf", "L_LowerLeg", "l_lowerleg", "LeftShin", "leftshin", "mixamorig:LeftLeg", "mixamorig:LeftShin", "Bip01_L_Calf", "bip01_l_calf", "L_Calf", "l_calf" } },
            { "LeftFoot", new[] { "LeftFoot", "leftfoot", "L_Foot", "l_foot", "L_Ankle", "l_ankle", "mixamorig:LeftFoot", "mixamorig:LeftAnkle", "Bip01_L_Foot", "bip01_l_foot", "L_Ankle", "l_ankle" } },
            { "LeftToes", new[] { "LeftToes", "lefttoes", "L_Toes", "l_toes", "L_Toe", "l_toe", "mixamorig:LeftToes", "mixamorig:LeftToe", "Bip01_L_Toe0", "bip01_l_toe0" } },
            { "RightUpLeg", new[] { "RightUpLeg", "rightupleg", "R_Thigh", "r_thigh", "R_UpperLeg", "r_upperleg", "RightThigh", "rightthigh", "mixamorig:RightUpLeg", "mixamorig:RightThigh", "Bip01_R_Thigh", "bip01_r_thigh", "R_Thigh", "r_thigh" } },
            { "RightLeg", new[] { "RightLeg", "rightleg", "R_Calf", "r_calf", "R_LowerLeg", "r_lowerleg", "RightShin", "rightshin", "mixamorig:RightLeg", "mixamorig:RightShin", "Bip01_R_Calf", "bip01_r_calf", "R_Calf", "r_calf" } },
            { "RightFoot", new[] { "RightFoot", "rightfoot", "R_Foot", "r_foot", "R_Ankle", "r_ankle", "mixamorig:RightFoot", "mixamorig:RightAnkle", "Bip01_R_Foot", "bip01_r_foot", "R_Ankle", "r_ankle" } },
            { "RightToes", new[] { "RightToes", "righttoes", "R_Toes", "r_toes", "R_Toe", "r_toe", "mixamorig:RightToes", "mixamorig:RightToe", "Bip01_R_Toe0", "bip01_r_toe0" } }
        };

        // Bones dos dedos (15 por mão = 30 total) - cobertura total Mixamo/Quaternius
        static readonly Dictionary<string, string[]> FingerAliases = new Dictionary<string, string[]>
        {
            { "LeftHandThumb1", new[] { "LeftHandThumb1", "lefthumb1", "L_Thumb1", "l_thumb1", "mixamorig:LeftHandThumb1", "Bip01_L_Finger0", "bip01_l_finger0" } },
            { "LeftHandThumb2", new[] { "LeftHandThumb2", "lefthumb2", "L_Thumb2", "l_thumb2", "mixamorig:LeftHandThumb2", "Bip01_L_Finger01", "bip01_l_finger01" } },
            { "LeftHandThumb3", new[] { "LeftHandThumb3", "lefthumb3", "L_Thumb3", "l_thumb3", "mixamorig:LeftHandThumb3", "Bip01_L_Finger02", "bip01_l_finger02" } },
            { "LeftHandIndex1", new[] { "LeftHandIndex1", "leftindex1", "L_Index1", "l_index1", "mixamorig:LeftHandIndex1", "Bip01_L_Finger1", "bip01_l_finger1" } },
            { "LeftHandIndex2", new[] { "LeftHandIndex2", "leftindex2", "L_Index2", "l_index2", "mixamorig:LeftHandIndex2", "Bip01_L_Finger11", "bip01_l_finger11" } },
            { "LeftHandIndex3", new[] { "LeftHandIndex3", "leftindex3", "L_Index3", "l_index3", "mixamorig:LeftHandIndex3", "Bip01_L_Finger12", "bip01_l_finger12" } },
            { "LeftHandMiddle1", new[] { "LeftHandMiddle1", "leftmiddle1", "L_Middle1", "l_middle1", "mixamorig:LeftHandMiddle1", "Bip01_L_Finger2", "bip01_l_finger2" } },
            { "LeftHandMiddle2", new[] { "LeftHandMiddle2", "leftmiddle2", "L_Middle2", "l_middle2", "mixamorig:LeftHandMiddle2", "Bip01_L_Finger21", "bip01_l_finger21" } },
            { "LeftHandMiddle3", new[] { "LeftHandMiddle3", "leftmiddle3", "L_Middle3", "l_middle3", "mixamorig:LeftHandMiddle3", "Bip01_L_Finger22", "bip01_l_finger22" } },
            { "LeftHandRing1", new[] { "LeftHandRing1", "leftring1", "L_Ring1", "l_ring1", "mixamorig:LeftHandRing1", "Bip01_L_Finger3", "bip01_l_finger3" } },
            { "LeftHandRing2", new[] { "LeftHandRing2", "leftring2", "L_Ring2", "l_ring2", "mixamorig:LeftHandRing2", "Bip01_L_Finger31", "bip01_l_finger31" } },
            { "LeftHandRing3", new[] { "LeftHandRing3", "leftring3", "L_Ring3", "l_ring3", "mixamorig:LeftHandRing3", "Bip01_L_Finger32", "bip01_l_finger32" } },
            { "LeftHandPinky1", new[] { "LeftHandPinky1", "leftpinky1", "L_Pinky1", "l_pinky1", "mixamorig:LeftHandPinky1", "Bip01_L_Finger4", "bip01_l_finger4" } },
            { "LeftHandPinky2", new[] { "LeftHandPinky2", "leftpinky2", "L_Pinky2", "l_pinky2", "mixamorig:LeftHandPinky2", "Bip01_L_Finger41", "bip01_l_finger41" } },
            { "LeftHandPinky3", new[] { "LeftHandPinky3", "leftpinky3", "L_Pinky3", "l_pinky3", "mixamorig:LeftHandPinky3", "Bip01_L_Finger42", "bip01_l_finger42" } },
            { "RightHandThumb1", new[] { "RightHandThumb1", "righthumb1", "R_Thumb1", "r_thumb1", "mixamorig:RightHandThumb1", "Bip01_R_Finger0", "bip01_r_finger0" } },
            { "RightHandThumb2", new[] { "RightHandThumb2", "righthumb2", "R_Thumb2", "r_thumb2", "mixamorig:RightHandThumb2", "Bip01_R_Finger01", "bip01_r_finger01" } },
            { "RightHandThumb3", new[] { "RightHandThumb3", "righthumb3", "R_Thumb3", "r_thumb3", "mixamorig:RightHandThumb3", "Bip01_R_Finger02", "bip01_r_finger02" } },
            { "RightHandIndex1", new[] { "RightHandIndex1", "rightindex1", "R_Index1", "r_index1", "mixamorig:RightHandIndex1", "Bip01_R_Finger1", "bip01_r_finger1" } },
            { "RightHandIndex2", new[] { "RightHandIndex2", "rightindex2", "R_Index2", "r_index2", "mixamorig:RightHandIndex2", "Bip01_R_Finger11", "bip01_r_finger11" } },
            { "RightHandIndex3", new[] { "RightHandIndex3", "rightindex3", "R_Index3", "r_index3", "mixamorig:RightHandIndex3", "Bip01_R_Finger12", "bip01_r_finger12" } },
            { "RightHandMiddle1", new[] { "RightHandMiddle1", "rightmiddle1", "R_Middle1", "r_middle1", "mixamorig:RightHandMiddle1", "Bip01_R_Finger2", "bip01_r_finger2" } },
            { "RightHandMiddle2", new[] { "RightHandMiddle2", "rightmiddle2", "R_Middle2", "r_middle2", "mixamorig:RightHandMiddle2", "Bip01_R_Finger21", "bip01_r_finger21" } },
            { "RightHandMiddle3", new[] { "RightHandMiddle3", "rightmiddle3", "R_Middle3", "r_middle3", "mixamorig:RightHandMiddle3", "Bip01_R_Finger22", "bip01_r_finger22" } },
            { "RightHandRing1", new[] { "RightHandRing1", "rightring1", "R_Ring1", "r_ring1", "mixamorig:RightHandRing1", "Bip01_R_Finger3", "bip01_r_finger3" } },
            { "RightHandRing2", new[] { "RightHandRing2", "rightring2", "R_Ring2", "r_ring2", "mixamorig:RightHandRing2", "Bip01_R_Finger31", "bip01_r_finger31" } },
            { "RightHandRing3", new[] { "RightHandRing3", "rightring3", "R_Ring3", "r_ring3", "mixamorig:RightHandRing3", "Bip01_R_Finger32", "bip01_r_finger32" } },
            { "RightHandPinky1", new[] { "RightHandPinky1", "rightpinky1", "R_Pinky1", "r_pinky1", "mixamorig:RightHandPinky1", "Bip01_R_Finger4", "bip01_r_finger4" } },
            { "RightHandPinky2", new[] { "RightHandPinky2", "rightpinky2", "R_Pinky2", "r_pinky2", "mixamorig:RightHandPinky2", "Bip01_R_Finger41", "bip01_r_finger41" } },
            { "RightHandPinky3", new[] { "RightHandPinky3", "rightpinky3", "R_Pinky3", "r_pinky3", "mixamorig:RightHandPinky3", "Bip01_R_Finger42", "bip01_r_finger42" } }
        };

        // Overrides específicos por personagem (para corrigir bone names únicos de cada modelo Quaternius)
        // Chave = nome do personagem (extraído do path), Valor = dict HumanoidBone -> boneNameRealNoModelo
        // DIAGNÓSTICO: rode "Carreta Joy > Diagnosticar Bones Personagens" para ver nomes reais de cada FBX
        static readonly Dictionary<string, Dictionary<string, string>> CharacterBoneOverrides = new Dictionary<string, Dictionary<string, string>>
        {
            // Arthur: corpo torto -> provável problema no spine (Chest/UpperChest) ou ombros
            // Quaternius costuma usar: Spine, Spine1, Spine2, Chest, UpperChest, Neck
            {
                "Arthur", new Dictionary<string, string>
                {
                    // Spine chain - Quaternius às vezes usa "Chest" em vez de "Spine1"
                    // { "Spine1", "Chest" },
                    // { "Spine2", "UpperChest" },
                    // Ombros - Quaternius usa "L_Clavicle"/"R_Clavicle"
                    // { "LeftShoulder", "L_Clavicle" },
                    // { "RightShoulder", "R_Clavicle" },
                }
            },
            // Afonso: pés virados para trás -> QUASE CERTO: LeftFoot/RightFoot trocados no modelo
            // Quaternius Universal Base usa: L_Foot/R_Foot OU LeftFoot/RightFoot
            // Se visualmente o pé "LeftFoot" está no lado direito, force o swap:
            {
                "Afonso", new Dictionary<string, string>
                {
                    // SWAP DOS PÉS - força mapeamento correto se modelo tem nomes invertidos
                    { "LeftFoot", "R_Foot" },   // "LeftFoot" Humanoid -> bone "R_Foot" do modelo
                    { "RightFoot", "L_Foot" },  // "RightFoot" Humanoid -> bone "L_Foot" do modelo
                    { "LeftToes", "R_Toes" },   // dedos acompanham
                    { "RightToes", "L_Toes" },
                    // Se o modelo usa LeftFoot/RightFoot (nomes completos) mas invertidos:
                    // { "LeftFoot", "RightFoot" },
                    // { "RightFoot", "LeftFoot" },
                    // { "LeftToes", "RightToes" },
                    // { "RightToes", "LeftToes" },
                }
            },
            // Chaves - Quaternius padrão (provavelmente OK sem overrides)
            { "Chaves", new Dictionary<string, string>() },
            // Fofão - pode ter proporções diferentes (mais largo)
            { "Fofao", new Dictionary<string, string>() },
            // Chapolin - padrão
            { "Chapolin", new Dictionary<string, string>() },
            // Máscara - padrão
            { "Mascara", new Dictionary<string, string>() },
            // Aranha (Homem-Aranha) - padrão
            { "Aranha", new Dictionary<string, string>() },
            // Capitão (Capitão América) - padrão
            { "Capitao", new Dictionary<string, string>() },
            // Hulk - pode ter escala diferente, mas bones mesmo padrão
            { "Hulk", new Dictionary<string, string>() },
        };

        // Lista ordenada de TODOS os bones Humanoid obrigatórios (para validação)
        static readonly string[] AllRequiredHumanBones = new[]
        {
            "Hips", "Spine", "Spine1", "Spine2", "Neck", "Head",
            "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
            "RightShoulder", "RightArm", "RightForeArm", "RightHand",
            "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToes",
            "RightUpLeg", "RightLeg", "RightFoot", "RightToes"
        };

        void OnPreprocessModel()
        {
            var mi = (ModelImporter)assetImporter;
            if (IsChar(assetPath))
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importBlendShapes = false;
                mi.meshCompression = ModelImporterMeshCompression.Off;
                mi.optimizeGameObjects = false;
                mi.importNormals = ModelImporterNormals.Import;
                mi.importTangents = ModelImporterTangents.CalculateMikk;
                mi.isReadable = true;
                mi.skinWeights = ModelImporterSkinWeights.Standard;

                // SEMPRE usa HumanDescription padrão (esqueleto standard + mapeamento de nomes do modelo)
                // Isso garante que TODOS os 9 personagens tenham avatar IDÊNTICO → retargeting Mixamo perfeito
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                SetupStandardHumanDescription(mi);
            }
            else if (IsAnim(assetPath))
            {
                mi.animationType = ModelImporterAnimationType.Human;
                // Animações criam próprio avatar (Mixamo/Quaternius/CMU têm esqueletos próprios)
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = true;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.animationCompression = ModelImporterAnimationCompression.Optimal;
                mi.resampleCurves = true;
            }
            else if (assetPath.Contains("/Resources/Houses/"))
            {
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
                tt.filterMode = FilterMode.Point; tt.mipmapEnabled = false; tt.textureCompression = TextureImporterCompression.Uncompressed;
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

        // ---------- Avatar Humanoid PADRÃO (esqueleto standard + nomes do modelo) ----------
        void SetupStandardHumanDescription(ModelImporter mi)
        {
            // Carrega modelo para obter nomes reais dos bones
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (go == null) return;

            var allTransforms = go.GetComponentsInChildren<Transform>()
                .Where(t => t.GetComponent<SkinnedMeshRenderer>() == null)
                .ToDictionary(t => t.name, t => t);

            // Extrai nome do personagem do path (ex: "Assets/Resources/Characters/Arthur/Arthur.fbx" -> "Arthur")
            string characterName = ExtractCharacterName(assetPath);
            var overrides = CharacterBoneOverrides.ContainsKey(characterName) ? CharacterBoneOverrides[characterName] : null;

            var humanBones = new List<HumanBone>();
            var missingBones = new List<string>();
            var matchedBones = new Dictionary<string, string>(); // para log detalhado

            // Mapeia TODOS os bones Humanoid obrigatórios
            foreach (var humanName in AllRequiredHumanBones)
            {
                string boneName = null;

                // 1. Tenta override específico do personagem (prioridade máxima)
                if (overrides != null && overrides.TryGetValue(humanName, out var overrideName))
                {
                    if (allTransforms.ContainsKey(overrideName))
                    {
                        boneName = overrideName;
                        matchedBones[humanName] = boneName + " (override)";
                    }
                }

                // 2. Tenta aliases padrão
                if (boneName == null && BoneAliases.TryGetValue(humanName, out var aliases))
                {
                    boneName = FindBoneStrict(allTransforms, aliases);
                    if (boneName != null)
                    {
                        matchedBones[humanName] = boneName + " (alias)";
                    }
                }

                if (boneName != null)
                {
                    humanBones.Add(new HumanBone
                    {
                        humanName = humanName,
                        boneName = boneName
                    });
                }
                else
                {
                    missingBones.Add(humanName);
                }
            }

            // Dedos (opcionais mas importantes)
            foreach (var kv in FingerAliases)
            {
                // Tenta override primeiro
                string boneName = null;
                if (overrides != null && overrides.TryGetValue(kv.Key, out var overrideName))
                {
                    if (allTransforms.ContainsKey(overrideName))
                        boneName = overrideName;
                }
                if (boneName == null)
                    boneName = FindBoneStrict(allTransforms, kv.Value);

                if (boneName != null)
                {
                    humanBones.Add(new HumanBone
                    {
                        humanName = kv.Key,
                        boneName = boneName
                    });
                    matchedBones[kv.Key] = boneName;
                }
            }

            if (humanBones.Count == 0) return;

            // Log detalhado de TODOS os bones mapeados para debug
            var logParts = matchedBones.Select(kv => $"{kv.Key}={kv.Value}").ToArray();
            Debug.Log($"[ImportRules] {characterName} ({assetPath}): {humanBones.Count} bones mapeados: {string.Join(", ", logParts)}");

            if (missingBones.Count > 0)
            {
                Debug.LogWarning($"[ImportRules] {characterName}: bones Humanoid NÃO encontrados ({missingBones.Count}): {string.Join(", ", missingBones)}");
            }

            // ESQUELETO STANDARD (proporções humanas ideais, não do modelo)
            // Isso garante retargeting IDÊNTICO para todos personagens
            var skeletonBones = BuildStandardSkeleton(humanBones);

            var hd = new HumanDescription
            {
                human = humanBones.ToArray(),
                skeleton = skeletonBones,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0.08f,
                hasTranslationDoF = false
            };

            mi.humanDescription = hd;
        }

        // Extrai nome do personagem do path do asset
        // Ex: "Assets/Resources/Characters/Arthur/Arthur.fbx" -> "Arthur"
        static string ExtractCharacterName(string path)
        {
            // Procura por "/Resources/Characters/" ou "/Resources/People/"
            int idx = path.IndexOf("/Resources/Characters/");
            if (idx < 0) idx = path.IndexOf("/Resources/People/");
            if (idx < 0) return "Unknown";

            // Pula até depois de "/Characters/" ou "/People/"
            int start = idx + "/Resources/Characters/".Length;
            if (path.IndexOf("/Resources/People/") >= 0)
                start = idx + "/Resources/People/".Length;

            // Pega o próximo segmento (nome da pasta do personagem)
            int end = path.IndexOf('/', start);
            if (end < 0) end = path.Length;
            return path.Substring(start, end - start);
        }

        // Busca ESTrita de bone - SEM match parcial (evita swap Left/Right por conter "Foot")
        static string FindBoneStrict(Dictionary<string, Transform> allBones, string[] aliases)
        {
            // 1. Match exato (case-sensitive) - prioridade máxima
            foreach (var alias in aliases)
            {
                if (allBones.ContainsKey(alias)) return alias;
            }
            // 2. Match case-insensitive
            foreach (var alias in aliases)
            {
                var match = allBones.Keys.FirstOrDefault(k => k.Equals(alias, System.StringComparison.OrdinalIgnoreCase));
                if (match != null) return match;
            }
            // 3. REMOVIDO: Match parcial (contém) - CAUSA SWAP Left/Right!
            // Ex: procurando "RightFoot", achava "LeftFoot" porque contém "Foot"
            return null;
        }

        // Constrói esqueleto HUMANOIDE STANDARD (proporções ideais)
        // NÃO usa posições do modelo - usa proporções padrão Unity Humanoid
        SkeletonBone[] BuildStandardSkeleton(List<HumanBone> humanBones)
        {
            var skeletonList = new List<SkeletonBone>();
            var humanToBone = humanBones.ToDictionary(b => b.humanName, b => b.boneName);

            // Hierarquia standard com posições relativas ideais (em metros, escala ~1.7m)
            var standardBones = new Dictionary<string, (Vector3 pos, Quaternion rot, Vector3 scale, string parent)>
            {
                { "Hips",      (new Vector3(0, 0.9f, 0),      Quaternion.identity, Vector3.one, "") },
                { "Spine",     (new Vector3(0, 0.1f, 0),      Quaternion.identity, Vector3.one, "Hips") },
                { "Spine1",    (new Vector3(0, 0.12f, 0),     Quaternion.identity, Vector3.one, "Spine") },
                { "Spine2",    (new Vector3(0, 0.12f, 0),     Quaternion.identity, Vector3.one, "Spine1") },
                { "Neck",      (new Vector3(0, 0.1f, 0),      Quaternion.identity, Vector3.one, "Spine2") },
                { "Head",      (new Vector3(0, 0.1f, 0),      Quaternion.identity, Vector3.one, "Neck") },
                { "LeftShoulder",  (new Vector3(-0.15f, 0.15f, 0), Quaternion.identity, Vector3.one, "Spine2") },
                { "LeftArm",       (new Vector3(-0.25f, 0, 0),     Quaternion.identity, Vector3.one, "LeftShoulder") },
                { "LeftForeArm",   (new Vector3(-0.25f, 0, 0),     Quaternion.identity, Vector3.one, "LeftArm") },
                { "LeftHand",      (new Vector3(-0.1f, 0, 0),      Quaternion.identity, Vector3.one, "LeftForeArm") },
                { "RightShoulder", (new Vector3(0.15f, 0.15f, 0),  Quaternion.identity, Vector3.one, "Spine2") },
                { "RightArm",      (new Vector3(0.25f, 0, 0),      Quaternion.identity, Vector3.one, "RightShoulder") },
                { "RightForeArm",  (new Vector3(0.25f, 0, 0),      Quaternion.identity, Vector3.one, "RightArm") },
                { "RightHand",     (new Vector3(0.1f, 0, 0),       Quaternion.identity, Vector3.one, "RightForeArm") },
                // UpperLegs: modelos Quaternius têm roll Z≈180° no bind pose → match com Quaternion.Euler(0,0,180)
                { "LeftUpLeg",  (new Vector3(-0.1f, -0.4f, 0),  Quaternion.Euler(0, 0, 180f), Vector3.one, "Hips") },
                { "LeftLeg",    (new Vector3(0, -0.4f, 0),     Quaternion.identity, Vector3.one, "LeftUpLeg") },
                { "LeftFoot",   (new Vector3(0, -0.1f, 0.05f), Quaternion.identity, Vector3.one, "LeftLeg") },
                { "LeftToes",   (new Vector3(0, 0, 0.08f),       Quaternion.identity, Vector3.one, "LeftFoot") },
                { "RightUpLeg", (new Vector3(0.1f, -0.4f, 0),   Quaternion.Euler(0, 0, 180f), Vector3.one, "Hips") },
                { "RightLeg",   (new Vector3(0, -0.4f, 0),     Quaternion.identity, Vector3.one, "RightUpLeg") },
                { "RightFoot",  (new Vector3(0, -0.1f, 0.05f), Quaternion.identity, Vector3.one, "RightLeg") },
                { "RightToes",  (new Vector3(0, 0, 0.08f),       Quaternion.identity, Vector3.one, "RightFoot") }
            };

            // Ordem top-down para hierarquia correta
            var boneOrder = new[]
            {
                "Hips",
                "Spine", "Spine1", "Spine2", "Neck", "Head",
                "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
                "RightShoulder", "RightArm", "RightForeArm", "RightHand",
                "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToes",
                "RightUpLeg", "RightLeg", "RightFoot", "RightToes"
            };

            foreach (var humanName in boneOrder)
            {
                if (!standardBones.TryGetValue(humanName, out var std)) continue;
                if (!humanToBone.ContainsKey(humanName)) continue; // bone não mapeado no modelo

                skeletonList.Add(new SkeletonBone
                {
                    name = humanToBone[humanName], // nome REAL do bone no modelo
                    position = std.pos,
                    rotation = std.rot,
                    scale = std.scale
                });
            }

            // Dedos: posições standard relativas à mão
            var fingerOffsets = new Dictionary<string, Vector3>
            {
                { "LeftHandThumb1",  new Vector3(-0.02f, 0, 0.02f) },
                { "LeftHandThumb2",  new Vector3(-0.03f, 0, 0.03f) },
                { "LeftHandThumb3",  new Vector3(-0.02f, 0, 0.02f) },
                { "LeftHandIndex1",  new Vector3(0.02f, 0, 0.03f) },
                { "LeftHandIndex2",  new Vector3(0.03f, 0, 0.02f) },
                { "LeftHandIndex3",  new Vector3(0.02f, 0, 0.01f) },
                { "LeftHandMiddle1", new Vector3(0.03f, 0, 0.03f) },
                { "LeftHandMiddle2", new Vector3(0.04f, 0, 0.02f) },
                { "LeftHandMiddle3", new Vector3(0.03f, 0, 0.01f) },
                { "LeftHandRing1",   new Vector3(0.02f, 0, -0.02f) },
                { "LeftHandRing2",   new Vector3(0.03f, 0, -0.03f) },
                { "LeftHandRing3",   new Vector3(0.02f, 0, -0.01f) },
                { "LeftHandPinky1",  new Vector3(0.01f, 0, -0.03f) },
                { "LeftHandPinky2",  new Vector3(0.02f, 0, -0.04f) },
                { "LeftHandPinky3",  new Vector3(0.01f, 0, -0.01f) },
                { "RightHandThumb1", new Vector3(0.02f, 0, 0.02f) },
                { "RightHandThumb2", new Vector3(0.03f, 0, 0.03f) },
                { "RightHandThumb3", new Vector3(0.02f, 0, 0.02f) },
                { "RightHandIndex1", new Vector3(-0.02f, 0, 0.03f) },
                { "RightHandIndex2", new Vector3(-0.03f, 0, 0.02f) },
                { "RightHandIndex3", new Vector3(-0.02f, 0, 0.01f) },
                { "RightHandMiddle1", new Vector3(-0.03f, 0, 0.03f) },
                { "RightHandMiddle2", new Vector3(-0.04f, 0, 0.02f) },
                { "RightHandMiddle3", new Vector3(-0.03f, 0, 0.01f) },
                { "RightHandRing1",  new Vector3(-0.02f, 0, -0.02f) },
                { "RightHandRing2",  new Vector3(-0.03f, 0, -0.03f) },
                { "RightHandRing3",  new Vector3(-0.02f, 0, -0.01f) },
                { "RightHandPinky1", new Vector3(-0.01f, 0, -0.03f) },
                { "RightHandPinky2", new Vector3(-0.02f, 0, -0.04f) },
                { "RightHandPinky3", new Vector3(-0.01f, 0, -0.01f) }
            };

            foreach (var hb in humanBones)
            {
                if ((hb.humanName.StartsWith("LeftHand") || hb.humanName.StartsWith("RightHand")) &&
                    fingerOffsets.TryGetValue(hb.humanName, out var offset))
                {
                    skeletonList.Add(new SkeletonBone
                    {
                        name = hb.boneName,
                        position = offset,
                        rotation = Quaternion.identity,
                        scale = Vector3.one
                    });
                }
            }

            return skeletonList.ToArray();
        }
    }
}