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

        // Mapeamento padrão de nomes de bones (Humanoid -> nomes comuns em FBX)
        static readonly Dictionary<string, string[]> BoneAliases = new Dictionary<string, string[]>
        {
            { "Hips", new[] { "Hips", "hips", "pelvis", "Pelvis", "root", "Root" } },
            { "Spine", new[] { "Spine", "spine", "Spine1", "spine1" } },
            { "Spine1", new[] { "Spine1", "spine1", "Spine2", "spine2", "Chest", "chest" } },
            { "Spine2", new[] { "Spine2", "spine2", "Spine3", "spine3", "UpperChest", "upperchest", "Neck", "neck" } },
            { "Neck", new[] { "Neck", "neck", "Neck1", "neck1" } },
            { "Head", new[] { "Head", "head", "Head1", "head1" } },
            { "LeftShoulder", new[] { "LeftShoulder", "leftshoulder", "L_Shoulder", "l_shoulder", "L_Clavicle", "l_clavicle", "Clavicle_L", "clavicle_l" } },
            { "LeftArm", new[] { "LeftArm", "leftarm", "L_UpperArm", "l_upperarm", "LeftUpArm", "leftuparm" } },
            { "LeftForeArm", new[] { "LeftForeArm", "leftforearm", "L_Forearm", "l_forearm", "L_LowerArm", "l_lowerarm" } },
            { "LeftHand", new[] { "LeftHand", "lefthand", "L_Hand", "l_hand", "L_Wrist", "l_wrist" } },
            { "RightShoulder", new[] { "RightShoulder", "rightshoulder", "R_Shoulder", "r_shoulder", "R_Clavicle", "r_clavicle", "Clavicle_R", "clavicle_r" } },
            { "RightArm", new[] { "RightArm", "rightarm", "R_UpperArm", "r_upperarm", "RightUpArm", "rightuparm" } },
            { "RightForeArm", new[] { "RightForeArm", "rightforearm", "R_Forearm", "r_forearm", "R_LowerArm", "r_lowerarm" } },
            { "RightHand", new[] { "RightHand", "righthand", "R_Hand", "r_hand", "R_Wrist", "r_wrist" } },
            { "LeftUpLeg", new[] { "LeftUpLeg", "leftupleg", "L_Thigh", "l_thigh", "L_UpperLeg", "l_upperleg", "LeftThigh", "leftthigh" } },
            { "LeftLeg", new[] { "LeftLeg", "leftleg", "L_Calf", "l_calf", "L_LowerLeg", "l_lowerleg", "LeftShin", "leftshin" } },
            { "LeftFoot", new[] { "LeftFoot", "leftfoot", "L_Foot", "l_foot", "L_Ankle", "l_ankle" } },
            { "LeftToes", new[] { "LeftToes", "lefttoes", "L_Toes", "l_toes", "L_Toe", "l_toe" } },
            { "RightUpLeg", new[] { "RightUpLeg", "rightupleg", "R_Thigh", "r_thigh", "R_UpperLeg", "r_upperleg", "RightThigh", "rightthigh" } },
            { "RightLeg", new[] { "RightLeg", "rightleg", "R_Calf", "r_calf", "R_LowerLeg", "r_lowerleg", "RightShin", "rightshin" } },
            { "RightFoot", new[] { "RightFoot", "rightfoot", "R_Foot", "r_foot", "R_Ankle", "r_ankle" } },
            { "RightToes", new[] { "RightToes", "righttoes", "R_Toes", "r_toes", "R_Toe", "r_toe" } }
        };

        // Bones dos dedos (opcionais, mas bons ter)
        static readonly Dictionary<string, string[]> FingerAliases = new Dictionary<string, string[]>
        {
            { "LeftHandThumb1", new[] { "LeftHandThumb1", "lefthumb1", "L_Thumb1", "l_thumb1" } },
            { "LeftHandThumb2", new[] { "LeftHandThumb2", "lefthumb2", "L_Thumb2", "l_thumb2" } },
            { "LeftHandThumb3", new[] { "LeftHandThumb3", "lefthumb3", "L_Thumb3", "l_thumb3" } },
            { "LeftHandIndex1", new[] { "LeftHandIndex1", "leftindex1", "L_Index1", "l_index1" } },
            { "LeftHandIndex2", new[] { "LeftHandIndex2", "leftindex2", "L_Index2", "l_index2" } },
            { "LeftHandIndex3", new[] { "LeftHandIndex3", "leftindex3", "L_Index3", "l_index3" } },
            { "LeftHandMiddle1", new[] { "LeftHandMiddle1", "leftmiddle1", "L_Middle1", "l_middle1" } },
            { "LeftHandMiddle2", new[] { "LeftHandMiddle2", "leftmiddle2", "L_Middle2", "l_middle2" } },
            { "LeftHandMiddle3", new[] { "LeftHandMiddle3", "leftmiddle3", "L_Middle3", "l_middle3" } },
            { "LeftHandRing1", new[] { "LeftHandRing1", "leftring1", "L_Ring1", "l_ring1" } },
            { "LeftHandRing2", new[] { "LeftHandRing2", "leftring2", "L_Ring2", "l_ring2" } },
            { "LeftHandRing3", new[] { "LeftHandRing3", "leftring3", "L_Ring3", "l_ring3" } },
            { "LeftHandPinky1", new[] { "LeftHandPinky1", "leftpinky1", "L_Pinky1", "l_pinky1" } },
            { "LeftHandPinky2", new[] { "LeftHandPinky2", "leftpinky2", "L_Pinky2", "l_pinky2" } },
            { "LeftHandPinky3", new[] { "LeftHandPinky3", "leftpinky3", "L_Pinky3", "l_pinky3" } },
            { "RightHandThumb1", new[] { "RightHandThumb1", "righthumb1", "R_Thumb1", "r_thumb1" } },
            { "RightHandThumb2", new[] { "RightHandThumb2", "righthumb2", "R_Thumb2", "r_thumb2" } },
            { "RightHandThumb3", new[] { "RightHandThumb3", "righthumb3", "R_Thumb3", "r_thumb3" } },
            { "RightHandIndex1", new[] { "RightHandIndex1", "rightindex1", "R_Index1", "r_index1" } },
            { "RightHandIndex2", new[] { "RightHandIndex2", "rightindex2", "R_Index2", "r_index2" } },
            { "RightHandIndex3", new[] { "RightHandIndex3", "rightindex3", "R_Index3", "r_index3" } },
            { "RightHandMiddle1", new[] { "RightHandMiddle1", "rightmiddle1", "R_Middle1", "r_middle1" } },
            { "RightHandMiddle2", new[] { "RightHandMiddle2", "rightmiddle2", "R_Middle2", "r_middle2" } },
            { "RightHandMiddle3", new[] { "RightHandMiddle3", "rightmiddle3", "R_Middle3", "r_middle3" } },
            { "RightHandRing1", new[] { "RightHandRing1", "rightring1", "R_Ring1", "r_ring1" } },
            { "RightHandRing2", new[] { "RightHandRing2", "rightring2", "R_Ring2", "r_ring2" } },
            { "RightHandRing3", new[] { "RightHandRing3", "rightring3", "R_Ring3", "r_ring3" } },
            { "RightHandPinky1", new[] { "RightHandPinky1", "rightpinky1", "R_Pinky1", "r_pinky1" } },
            { "RightHandPinky2", new[] { "RightHandPinky2", "rightpinky2", "R_Pinky2", "r_pinky2" } },
            { "RightHandPinky3", new[] { "RightHandPinky3", "rightpinky3", "R_Pinky3", "r_pinky3" } }
        };

        void OnPreprocessModel()
        {
            var mi = (ModelImporter)assetImporter;
            if (IsChar(assetPath))
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importBlendShapes = false;
                mi.meshCompression = ModelImporterMeshCompression.Off;
                mi.optimizeGameObjects = false;
                mi.importNormals = ModelImporterNormals.Import;
                mi.importTangents = ModelImporterTangents.CalculateMikk;
                mi.isReadable = true; // precisa ser readable para acessar hierarchy
                mi.skinWeights = ModelImporterSkinWeights.Standard;

                // Configura avatar humanoid automático por nome de bone
                SetupHumanDescription(mi);
            }
            else if (IsAnim(assetPath))
            {
                mi.animationType = ModelImporterAnimationType.Human;
                // Estado original/importado: cada animação cria o próprio Avatar a partir do seu esqueleto
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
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
            bool livre = assetPath.Contains("/Animations/Livres/") || assetPath.Contains("/Animations/CMU/");   // Quaternius (CC0) e CMU: corpo virado pela orientação do esqueleto
            bool grounded = GroundedClips.Contains(file);
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = loop;
                c.loopPose = loop;
                c.lockRootRotation = true;           // não gira o corpo sozinho
                c.keepOriginalOrientation = !livre;
                if (file == "Escalar")
                {
                    // escalar: quem sobe o menino até o topo da mureta é o jogo; a pose não pode subir junto
                    c.lockRootHeightY = false; c.keepOriginalPositionY = false; c.heightFromFeet = false;
                }
                else if (grounded)
                {
                    // andar/correr/parado/dançar/sentado: mede altura direto pelos pés -> nunca afunda nem flutua no asfalto!
                    c.lockRootHeightY = true; c.keepOriginalPositionY = false; c.heightFromFeet = true;
                }
                else if (file == "PuloAr_Loop" || file == "Ninja_Loop")
                {
                    // pose no ar: a gravidade/física do CharacterController já controla a altura do corpo
                    c.lockRootHeightY = true; c.keepOriginalPositionY = false; c.heightFromFeet = true;
                }
                else
                {
                    // acrobacias com salto próprio (mortal, flip, estrela, rolamento...): mantém o arco vertical da captura
                    c.lockRootHeightY = true; c.keepOriginalPositionY = true; c.heightFromFeet = false;
                }
                // deslocamento para a frente/lados vira root motion (pelo centro de massa):
                // nos ciclos (andar/correr/dançar) o jogo ignora; nas acrobacias o jogo aplica com gravidade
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
                // músicas longas: tocam direto do arquivo (sem ocupar dezenas de MB de memória)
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
                // mapa de cores do chão de Ponta Grossa (3528 x 3730, 4 m por pixel)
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
                // paleta de cores dos carros: pixels nítidos, sem compressão que borre as cores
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

        // ---------- Avatar Humanoid automático ----------
        void SetupHumanDescription(ModelImporter mi)
        {
            // Carrega o modelo temporário para inspecionar hierarchy
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (go == null) return;

            var allTransforms = go.GetComponentsInChildren<Transform>()
                .Where(t => t.GetComponent<SkinnedMeshRenderer>() == null)
                .ToDictionary(t => t.name, t => t);

            var humanBones = new List<HumanBone>();

            // Bones principais - mapeia nomes Humanoid para nomes do modelo
            foreach (var kv in BoneAliases)
            {
                var boneName = FindBone(allTransforms, kv.Value);
                if (boneName != null)
                {
                    humanBones.Add(new HumanBone
                    {
                        humanName = kv.Key,
                        boneName = boneName
                    });
                }
            }

            // Dedos (opcional)
            foreach (var kv in FingerAliases)
            {
                var boneName = FindBone(allTransforms, kv.Value);
                if (boneName != null)
                {
                    humanBones.Add(new HumanBone
                    {
                        humanName = kv.Key,
                        boneName = boneName
                    });
                }
            }

            if (humanBones.Count == 0) return;

            // Constrói skeleton completo com hierarchy correta para proporções adequadas
            var skeletonBones = BuildSkeletonHierarchy(humanBones, allTransforms);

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

        // Constrói hierarchy completa de SkeletonBone para preservar proporções corporais
        SkeletonBone[] BuildSkeletonHierarchy(List<HumanBone> humanBones, Dictionary<string, Transform> allTransforms)
        {
            var skeletonList = new List<SkeletonBone>();
            var processed = new HashSet<string>();

            // Mapeia humanName -> boneName para lookup rápido
            var humanToBone = humanBones.ToDictionary(b => b.humanName, b => b.boneName);

            // Ordem de processamento: raiz primeiro, depois filhos (top-down)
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
                if (!humanToBone.TryGetValue(humanName, out var boneName)) continue;
                if (!allTransforms.TryGetValue(boneName, out var t)) continue;
                if (processed.Contains(boneName)) continue;

                var sb = new SkeletonBone
                {
                    name = boneName,
                    position = t.localPosition,
                    rotation = t.localRotation,
                    scale = t.localScale
                };
                skeletonList.Add(sb);
                processed.Add(boneName);
            }

            // Adiciona dedos se mapeados
            foreach (var hb in humanBones)
            {
                if (hb.humanName.StartsWith("LeftHand") || hb.humanName.StartsWith("RightHand"))
                {
                    if (!processed.Contains(hb.boneName) && allTransforms.TryGetValue(hb.boneName, out var t))
                    {
                        skeletonList.Add(new SkeletonBone
                        {
                            name = hb.boneName,
                            position = t.localPosition,
                            rotation = t.localRotation,
                            scale = t.localScale
                        });
                        processed.Add(hb.boneName);
                    }
                }
            }

            return skeletonList.ToArray();
        }

        static string FindBone(Dictionary<string, Transform> allBones, string[] aliases)
        {
            foreach (var alias in aliases)
            {
                if (allBones.ContainsKey(alias)) return alias;
            }
            // Busca case-insensitive
            foreach (var alias in aliases)
            {
                var match = allBones.Keys.FirstOrDefault(k => k.Equals(alias, System.StringComparison.OrdinalIgnoreCase));
                if (match != null) return match;
            }
            return null;
        }
    }
}
