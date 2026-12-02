using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CarretaJoy.EditorTools
{
    /// <summary>
    /// Monta o projeto inteiro por código (pipeline URP, materiais, cena, ajustes do Android)
    /// e gera o APK. Usado pelo GitHub Actions: -executeMethod CarretaJoy.EditorTools.Builder.BuildAndroid
    /// No editor: menu Carreta Joy > Preparar projeto / Gerar APK.
    /// </summary>
    public static class Builder
    {
        public const string VERSION = "0.10.26";
        public const int VERSION_CODE = 37;
        const string SCENE = "Assets/Scenes/Main.unity";

        [MenuItem("Carreta Joy/Preparar projeto")]
        public static void Setup()
        {
            Log("Preparando projeto " + VERSION);

            Directory.CreateDirectory("Assets/Settings");
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Resources/Materials");
            Directory.CreateDirectory("Assets/Editor");

            // importa animações de referência primeiro
            foreach (var refAnim in new[] { "Assets/Resources/Animations/Idle.fbx", "Assets/Resources/Animations/Livres/Passeio_Loop.fbx" })
                if (File.Exists(refAnim))
                    AssetDatabase.ImportAsset(refAnim, ImportAssetOptions.ForceUpdate);

            // --- PASSO 1: Importar Arthur com HumanDescription corrigida (CreateFromThisModel) ---
            string arthurPath = "Assets/Resources/Characters/Arthur/Arthur.fbx";
            if (File.Exists(arthurPath))
            {
                Log("Importando Arthur (create reference avatar)...");
                var arthurMi = AssetImporter.GetAtPath(arthurPath) as ModelImporter;
                if (arthurMi != null)
                {
                    arthurMi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    AssetDatabase.ImportAsset(arthurPath, ImportAssetOptions.ForceUpdate);
                }
            }

            // --- PASSO 2: Criar Avatar de Referência com pernas retas (AvatarBuilder) ---
            Avatar referenceAvatar = CreateReferenceAvatar(arthurPath);
            if (referenceAvatar == null)
            {
                Debug.LogError("Falha ao criar Avatar de Referência!");
                return;
            }

            string refAvatarPath = "Assets/Editor/ReferenceAvatar.asset";
            if (File.Exists(refAvatarPath))
                AssetDatabase.DeleteAsset(refAvatarPath);
            AssetDatabase.CreateAsset(referenceAvatar, refAvatarPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Log("Avatar de Referência salvo em: " + refAvatarPath);

            // --- PASSO 3: Importar TODOS personagens com CopyFromOther (usa reference avatar) ---
            string[] characters = { "Arthur", "Afonso", "Chaves", "Fofao", "Chapolin", "Mascara", "Aranha", "Capitao", "Hulk" };
            foreach (var charName in characters)
            {
                string fbxPath = $"Assets/Resources/Characters/{charName}/{charName}.fbx";
                if (!File.Exists(fbxPath)) continue;

                Log($"Importando {charName} (CopyFromOther)...");
                var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mi != null)
                {
                    mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    mi.sourceAvatar = referenceAvatar;
                    AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
                }
            }

            // animações e outros assets
            foreach (var dir in new[] { "Assets/Resources/Animations", "Assets/Resources/Vehicles", "Assets/Resources/People", "Assets/Resources/Traffic", "Assets/Resources/Houses", "Assets/Resources/City", "Assets/Resources/Sounds", "Assets/Resources/Music" })
                if (AssetDatabase.IsValidFolder(dir))
                    foreach (var guid in AssetDatabase.FindAssets("", new[] { dir }))
                        AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);

            // Diagnóstico de bones no CI (roda APÓS reimport final)
            DiagnoseCharacterBones.LogDiagnosisToConsole();

            SetupPipeline();
            SetupInputAxes();
            SetupMaterials();
            SetupScene();
            SetupPlayer();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Log("Projeto pronto");
        }

        /// <summary>
        /// Cria Avatar de Referência com esqueleto correto (pernas retas) a partir do modelo do Arthur.
        /// Usa AvatarBuilder.BuildHumanAvatar com HumanDescription corrigida.
        /// </summary>
        static Avatar CreateReferenceAvatar(string arthurFbxPath)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(arthurFbxPath);
            if (go == null) return null;

            // HumanDescription com esqueleto standard (pernas retas = UpperLeg rotation identity)
            var humanDesc = BuildCorrectedHumanDescription(go);
            if (humanDesc.human.Length == 0) return null;

            // Cria avatar procedural
            var avatar = AvatarBuilder.BuildHumanAvatar(go, humanDesc);
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogError("AvatarBuilder falhou: avatar inválido");
                return null;
            }

            avatar.name = "ReferenceAvatar";
            return avatar;
        }

        /// <summary>
        /// Constrói HumanDescription com esqueleto IDEAL (UpperLegs rotation = identity).
        /// Igual ao BuildStandardSkeleton do ImportRules, mas garante rotação 0 nas pernas.
        /// </summary>
        static HumanDescription BuildCorrectedHumanDescription(GameObject go)
        {
            var allTransforms = go.GetComponentsInChildren<Transform>()
                .Where(t => t.GetComponent<SkinnedMeshRenderer>() == null)
                .ToDictionary(t => t.name, t => t);

            // Usa os mesmos aliases do ImportRules para mapear bones
            var humanBones = new List<HumanBone>();
            var missingBones = new List<string>();

            // Bones principais (mesma lista do ImportRules.AllRequiredHumanBones)
            string[] requiredBones = new[]
            {
                "Hips", "Spine", "Chest", "UpperChest", "Neck", "Head",
                "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand",
                "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand",
                "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes",
                "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes"
            };

            // Aliases simplificados (Mesmo padrão do ImportRules.BoneAliases)
            var aliases = new Dictionary<string, string[]>
            {
                { "Hips", new[] { "Hips", "hips", "pelvis", "Pelvis", "root", "Root", "mixamorig:Hips", "Bip01", "Hip" } },
                { "Spine", new[] { "Spine", "spine", "Spine1", "spine1", "mixamorig:Spine", "Bip01_Spine", "Spine0" } },
                { "Chest", new[] { "Chest", "chest", "Spine2", "spine2", "mixamorig:Spine1", "mixamorig:Chest", "Bip01_Spine1" } },
                { "UpperChest", new[] { "UpperChest", "upperchest", "Spine3", "spine3", "mixamorig:Spine2", "mixamorig:UpperChest", "Bip01_Spine2" } },
                { "Neck", new[] { "Neck", "neck", "Neck1", "neck1", "mixamorig:Neck", "Bip01_Neck" } },
                { "Head", new[] { "Head", "head", "Head1", "head1", "mixamorig:Head", "Bip01_Head" } },
                { "LeftShoulder", new[] { "LeftShoulder", "leftshoulder", "L_Shoulder", "l_shoulder", "L_Clavicle", "l_clavicle", "Clavicle_L", "mixamorig:LeftShoulder", "mixamorig:LeftClavicle", "Bip01_L_Clavicle" } },
                { "LeftUpperArm", new[] { "LeftUpperArm", "leftupperarm", "L_UpperArm", "l_upperarm", "LeftArm", "leftarm", "mixamorig:LeftArm", "mixamorig:LeftUpperArm", "Bip01_L_UpperArm" } },
                { "LeftLowerArm", new[] { "LeftLowerArm", "leftlowerarm", "L_Forearm", "l_forearm", "L_LowerArm", "l_lowerarm", "LeftForeArm", "leftforearm", "mixamorig:LeftForeArm", "Bip01_L_Forearm" } },
                { "LeftHand", new[] { "LeftHand", "lefthand", "L_Hand", "l_hand", "L_Wrist", "l_wrist", "mixamorig:LeftHand", "mixamorig:LeftWrist", "Bip01_L_Hand" } },
                { "RightShoulder", new[] { "RightShoulder", "rightshoulder", "R_Shoulder", "r_shoulder", "R_Clavicle", "r_clavicle", "Clavicle_R", "mixamorig:RightShoulder", "mixamorig:RightClavicle", "Bip01_R_Clavicle" } },
                { "RightUpperArm", new[] { "RightUpperArm", "rightupperarm", "R_UpperArm", "r_upperarm", "RightArm", "rightarm", "mixamorig:RightArm", "mixamorig:RightUpperArm", "Bip01_R_UpperArm" } },
                { "RightLowerArm", new[] { "RightLowerArm", "rightlowerarm", "R_Forearm", "r_forearm", "R_LowerArm", "r_lowerarm", "RightForeArm", "rightforearm", "mixamorig:RightForeArm", "Bip01_R_Forearm" } },
                { "RightHand", new[] { "RightHand", "righthand", "R_Hand", "r_hand", "R_Wrist", "r_wrist", "mixamorig:RightHand", "mixamorig:RightWrist", "Bip01_R_Hand" } },
                { "LeftUpperLeg", new[] { "LeftUpperLeg", "leftupperleg", "L_Thigh", "l_thigh", "L_UpperLeg", "l_upperleg", "LeftUpLeg", "leftupleg", "mixamorig:LeftUpLeg", "mixamorig:LeftThigh", "Bip01_L_Thigh" } },
                { "LeftLowerLeg", new[] { "LeftLowerLeg", "leftlowerleg", "L_Calf", "l_calf", "L_LowerLeg", "l_lowerleg", "LeftLeg", "leftleg", "mixamorig:LeftLeg", "mixamorig:LeftShin", "Bip01_L_Calf" } },
                { "LeftFoot", new[] { "LeftFoot", "leftfoot", "L_Foot", "l_foot", "L_Ankle", "l_ankle", "mixamorig:LeftFoot", "mixamorig:LeftAnkle", "Bip01_L_Foot" } },
                { "LeftToes", new[] { "LeftToes", "lefttoes", "L_Toes", "l_toes", "L_Toe", "l_toe", "mixamorig:LeftToes", "Bip01_L_Toe0" } },
                { "RightUpperLeg", new[] { "RightUpperLeg", "rightupperleg", "R_Thigh", "r_thigh", "R_UpperLeg", "r_upperleg", "RightUpLeg", "rightupleg", "mixamorig:RightUpLeg", "mixamorig:RightThigh", "Bip01_R_Thigh" } },
                { "RightLowerLeg", new[] { "RightLowerLeg", "rightlowerleg", "R_Calf", "r_calf", "R_LowerLeg", "r_lowerleg", "RightLeg", "rightleg", "mixamorig:RightLeg", "mixamorig:RightShin", "Bip01_R_Calf" } },
                { "RightFoot", new[] { "RightFoot", "rightfoot", "R_Foot", "r_foot", "R_Ankle", "r_ankle", "mixamorig:RightFoot", "mixamorig:RightAnkle", "Bip01_R_Foot" } },
                { "RightToes", new[] { "RightToes", "righttoes", "R_Toes", "r_toes", "R_Toe", "r_toe", "mixamorig:RightToes", "Bip01_R_Toe0" } }
            };

            foreach (var humanName in requiredBones)
            {
                string boneName = FindBoneStrict(allTransforms, aliases.GetValueOrDefault(humanName, new string[0]));
                if (boneName != null)
                {
                    humanBones.Add(new HumanBone { humanName = humanName, boneName = boneName });
                }
                else
                {
                    missingBones.Add(humanName);
                }
            }

            if (missingBones.Count > 0)
                Log($"ReferenceAvatar: bones faltando ({missingBones.Count}): {string.Join(", ", missingBones)}");

            // Esqueleto IDEAL com pernas RETAS (UpperLeg rotation = identity)
            var skeletonBones = BuildIdealSkeleton(humanBones);

            return new HumanDescription
            {
                human = humanBones.ToArray(),
                skeleton = skeletonBones,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0.08f,
                hasTranslationDoF = false
            };
        }

        static string FindBoneStrict(Dictionary<string, Transform> allBones, string[] aliasList)
        {
            foreach (var alias in aliasList)
                if (allBones.ContainsKey(alias)) return alias;
            foreach (var alias in aliasList)
            {
                var match = allBones.Keys.FirstOrDefault(k => k.Equals(alias, System.StringComparison.OrdinalIgnoreCase));
                if (match != null) return match;
            }
            return null;
        }

        static SkeletonBone[] BuildIdealSkeleton(List<HumanBone> humanBones)
        {
            var skeletonList = new List<SkeletonBone>();
            var humanToBone = humanBones.ToDictionary(b => b.humanName, b => b.boneName);

            var standardBones = new Dictionary<string, (Vector3 pos, Quaternion rot, Vector3 scale, string parent)>
            {
                { "Hips",      (new Vector3(0, 0.9f, 0),      Quaternion.identity, Vector3.one, "") },
                { "Spine",     (new Vector3(0, 0.1f, 0),      Quaternion.identity, Vector3.one, "Hips") },
                { "Chest",     (new Vector3(0, 0.12f, 0),     Quaternion.identity, Vector3.one, "Spine") },
                { "UpperChest",(new Vector3(0, 0.12f, 0),     Quaternion.identity, Vector3.one, "Chest") },
                { "Neck",      (new Vector3(0, 0.1f, 0),      Quaternion.identity, Vector3.one, "UpperChest") },
                { "Head",      (new Vector3(0, 0.1f, 0),      Quaternion.identity, Vector3.one, "Neck") },
                { "LeftShoulder",  (new Vector3(-0.15f, 0.15f, 0), Quaternion.identity, Vector3.one, "UpperChest") },
                { "LeftUpperArm",  (new Vector3(-0.25f, 0, 0),     Quaternion.identity, Vector3.one, "LeftShoulder") },
                { "LeftLowerArm",  (new Vector3(-0.25f, 0, 0),     Quaternion.identity, Vector3.one, "LeftUpperArm") },
                { "LeftHand",      (new Vector3(-0.1f, 0, 0),      Quaternion.identity, Vector3.one, "LeftLowerArm") },
                { "RightShoulder", (new Vector3(0.15f, 0.15f, 0),  Quaternion.identity, Vector3.one, "UpperChest") },
                { "RightUpperArm", (new Vector3(0.25f, 0, 0),      Quaternion.identity, Vector3.one, "RightShoulder") },
                { "RightLowerArm", (new Vector3(0.25f, 0, 0),      Quaternion.identity, Vector3.one, "RightUpperArm") },
                { "RightHand",     (new Vector3(0.1f, 0, 0),       Quaternion.identity, Vector3.one, "RightLowerArm") },
                // PERNAS RETAS: UpperLeg rotation = identity (0°), NÃO 180°
                { "LeftUpperLeg",  (new Vector3(-0.1f, -0.4f, 0),  Quaternion.identity, Vector3.one, "Hips") },
                { "LeftLowerLeg",  (new Vector3(0, -0.4f, 0),     Quaternion.identity, Vector3.one, "LeftUpperLeg") },
                { "LeftFoot",      (new Vector3(0, -0.1f, 0.05f), Quaternion.identity, Vector3.one, "LeftLowerLeg") },
                { "LeftToes",      (new Vector3(0, 0, 0.08f),       Quaternion.identity, Vector3.one, "LeftFoot") },
                { "RightUpperLeg", (new Vector3(0.1f, -0.4f, 0),   Quaternion.identity, Vector3.one, "Hips") },
                { "RightLowerLeg", (new Vector3(0, -0.4f, 0),     Quaternion.identity, Vector3.one, "RightUpperLeg") },
                { "RightFoot",     (new Vector3(0, -0.1f, 0.05f), Quaternion.identity, Vector3.one, "RightLowerLeg") },
                { "RightToes",     (new Vector3(0, 0, 0.08f),       Quaternion.identity, Vector3.one, "RightFoot") }
            };

            var boneOrder = new[]
            {
                "Hips", "Spine", "Chest", "UpperChest", "Neck", "Head",
                "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand",
                "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand",
                "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes",
                "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes"
            };

            foreach (var humanName in boneOrder)
            {
                if (!standardBones.TryGetValue(humanName, out var std)) continue;
                if (!humanToBone.ContainsKey(humanName)) continue;

                skeletonList.Add(new SkeletonBone
                {
                    name = humanToBone[humanName],
                    position = std.pos,
                    rotation = std.rot,
                    scale = std.scale
                });
            }

            return skeletonList.ToArray();
        }

        // ---------------- URP ----------------
        static void SetupPipeline()
        {
            const string path = "Assets/Settings/URP.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null)
            {
                asset = UniversalRenderPipelineAsset.Create();
                AssetDatabase.CreateAsset(asset, path);
                // cria o renderer com os dados de pós-processamento padrão (bloom, tonemapping...)
                asset.LoadBuiltinRendererData(RendererType.UniversalRenderer);
            }
            asset.supportsHDR = true;
            asset.msaaSampleCount = 2;
            asset.renderScale = 1f;
            asset.shadowDistance = 60f;
            asset.shadowCascadeCount = 2;
            asset.mainLightShadowmapResolution = 2048;
            asset.maxAdditionalLightsCount = 8;
            // no URP 17.3 estes não têm "set" público: muda direto no asset serializado
            var so = new SerializedObject(asset);
            SetProp(so, "m_AdditionalLightsRenderingMode", (int)LightRenderingMode.PerPixel);
            SetProp(so, "m_AdditionalLightShadowsSupported", false);
            SetProp(so, "m_SoftShadowsSupported", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);

            GraphicsSettings.defaultRenderPipeline = asset;
            int cur = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(cur, false);

            // configurações globais do URP (cria se faltar)
            try
            {
                var gs = typeof(UniversalRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineGlobalSettings");
                var m = gs?.GetMethod("Ensure", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                m?.Invoke(null, new object[] { true });
            }
            catch (Exception e) { Debug.LogWarning("URP global settings: " + e.Message); }
        }

        static void SetProp(SerializedObject so, string name, object v)
        {
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogWarning("URP: campo não encontrado " + name); return; }
            if (v is bool b) p.boolValue = b; else p.intValue = (int)v;
        }

        // ---------------- controle de videogame ----------------
        /// <summary>Eixos "PadAxis1".."PadAxis12" (todos os controles) no Input Manager clássico.</summary>
        static void SetupInputAxes()
        {
            var objs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
            if (objs == null || objs.Length == 0) { Debug.LogWarning("InputManager.asset não encontrado"); return; }
            var so = new SerializedObject(objs[0]);
            var axes = so.FindProperty("m_Axes");
            for (int i = 1; i <= 12; i++)
            {
                string name = "PadAxis" + i;
                bool exists = false;
                for (int k = 0; k < axes.arraySize; k++)
                    if (axes.GetArrayElementAtIndex(k).FindPropertyRelative("m_Name").stringValue == name) { exists = true; break; }
                if (exists) continue;
                axes.arraySize++;
                var a = axes.GetArrayElementAtIndex(axes.arraySize - 1);
                a.FindPropertyRelative("m_Name").stringValue = name;
                a.FindPropertyRelative("descriptiveName").stringValue = "";
                a.FindPropertyRelative("descriptiveNegativeName").stringValue = "";
                a.FindPropertyRelative("negativeButton").stringValue = "";
                a.FindPropertyRelative("positiveButton").stringValue = "";
                a.FindPropertyRelative("altNegativeButton").stringValue = "";
                a.FindPropertyRelative("altPositiveButton").stringValue = "";
                a.FindPropertyRelative("gravity").floatValue = 0;
                a.FindPropertyRelative("dead").floatValue = 0.05f;
                a.FindPropertyRelative("sensitivity").floatValue = 1;
                a.FindPropertyRelative("snap").boolValue = false;
                a.FindPropertyRelative("invert").boolValue = false;
                a.FindPropertyRelative("type").intValue = 2;        // eixo de joystick
                a.FindPropertyRelative("axis").intValue = i - 1;
                a.FindPropertyRelative("joyNum").intValue = 0;      // qualquer controle
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Log("eixos do controle prontos");
        }

        // ---------------- materiais ----------------
        static void SetupMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new Exception("Shader URP/Lit não encontrado (URP não instalado?)");

            var m = Mat("Lit", lit);
            m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.25f);

            var g = Mat("Glow", lit);
            g.SetColor("_BaseColor", Color.white);
            g.EnableKeyword("_EMISSION");
            g.SetColor("_EmissionColor", Color.white * 2f);
            g.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            // variante com textura de emissão (janelas dos prédios)
            var w = Mat("GlowMap", lit);
            w.EnableKeyword("_EMISSION");
            w.SetTexture("_EmissionMap", Texture2D.whiteTexture);
            w.SetColor("_EmissionColor", Color.white);

            foreach (var kid in new[] { "Arthur", "Afonso", "Chaves", "Fofao", "Chapolin", "Mascara", "Aranha", "Capitao", "Hulk" })
            {
                var k = Mat("Kid_" + kid, lit);
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/Characters/{kid}/{kid}_albedo.jpg");
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/Characters/{kid}/{kid}_normal.png");
                k.SetTexture("_BaseMap", albedo);
                k.SetColor("_BaseColor", Color.white);
                if (normal != null) { k.SetTexture("_BumpMap", normal); k.SetFloat("_BumpScale", 0.8f); k.EnableKeyword("_NORMALMAP"); }
                k.SetFloat("_Smoothness", 0.12f); k.SetFloat("_Metallic", 0f);
                k.SetFloat("_EnvironmentReflections", 0f);
            }

            var v = Mat("Carreta", lit);
            v.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Vehicles/Carreta_albedo.jpg"));
            var vn = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Vehicles/Carreta_normal.png");
            if (vn != null) { v.SetTexture("_BumpMap", vn); v.EnableKeyword("_NORMALMAP"); }
            v.SetFloat("_Smoothness", 0.45f); v.SetFloat("_Metallic", 0.1f);
            // carros da cidade (Kenney, CC0): uma textura de cores para todos
            var tr = Mat("Transito", lit);
            tr.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Traffic/colormap.png"));
            tr.SetColor("_BaseColor", Color.white); tr.SetFloat("_Smoothness", 0.5f); tr.SetFloat("_Metallic", 0.15f);
            var sky = Mat("Ceu", Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunSize", 0.04f); sky.SetFloat("_AtmosphereThickness", 0.9f); sky.SetFloat("_Exposure", 1.25f);
            AssetDatabase.SaveAssets();
        }

        static Material Mat(string name, Shader sh)
        {
            string p = "Assets/Resources/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(sh) { name = name }; AssetDatabase.CreateAsset(m, p); }
            else m.shader = sh;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------- cena ----------------
        static void SetupScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Jogo");
            go.AddComponent<Game>();
            // a neblina precisa estar ligada na cena para o shader dela entrar no APK
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 120; RenderSettings.fogEndDistance = 420;
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Materials/Ceu.mat");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Lightmapping.bakedGI = false; Lightmapping.realtimeGI = false;
            EditorSceneManager.SaveScene(scene, SCENE);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE, true) };
        }

        // ---------------- Android ----------------
        static void SetupPlayer()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "Familia";
            PlayerSettings.productName = "Carreta Joy 3D";
            PlayerSettings.SetApplicationIdentifier(android, "com.familia.carretajoy");
            PlayerSettings.bundleVersion = VERSION;
            PlayerSettings.Android.bundleVersionCode = VERSION_CODE;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel33;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.forceInternetPermission = true;   // atualizador
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.runInBackground = false;

            // ícones: Android usa a versão quadrada (o sistema recorta); Windows a arredondada
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon.png");
            var iconSq = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/IconSquare.png") ?? icon;
            if (icon != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                foreach (var (t, tex) in new[] { (NamedBuildTarget.Android, iconSq), (NamedBuildTarget.Standalone, icon) })
                {
                    var sizes = PlayerSettings.GetIconSizes(t, IconKind.Application);
                    var arr = new Texture2D[sizes.Length];
                    for (int i = 0; i < arr.Length; i++) arr[i] = tex;
                    if (arr.Length > 0) PlayerSettings.SetIcons(t, arr, IconKind.Application);
                }
            }

            // mesma chave do APK atual (no futuro uma versão pode atualizar a outra)
            string ks = Path.GetFullPath(Path.Combine(Application.dataPath, "../../keystore/debug.keystore"));
            if (File.Exists(ks))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ks;
                PlayerSettings.Android.keystorePass = "android";
                PlayerSettings.Android.keyaliasName = "androiddebugkey";
                PlayerSettings.Android.keyaliasPass = "android";
            }
            else Debug.LogWarning("Chave não encontrada em " + ks + " (usa a de depuração do Unity)");
            EditorUserBuildSettings.buildAppBundle = false;
        }

        // ---------------- build ----------------
        [MenuItem("Carreta Joy/Gerar APK")]
        public static void BuildAndroid()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            Setup();
            string outPath = Arg("-customBuildPath") ?? "build/Android/CarretaJoy3D.apk";
            if (!outPath.EndsWith(".apk")) outPath = Path.Combine(outPath, "CarretaJoy3D.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            var opt = new BuildPlayerOptions
            {
                scenes = new[] { SCENE },
                locationPathName = outPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opt);
            var s = report.summary;
            Log($"Resultado: {s.result}  tamanho: {s.totalSize / (1024 * 1024)} MB  erros: {s.totalErrors}  saída: {outPath}");
            if (s.result != BuildResult.Succeeded)
            {
                var errors = string.Join("\n", s.messages.Where(m => m.type == LogType.Error).Select(m => m.content));
                throw new Exception("Falha ao gerar o APK: " + s.result + "\nErros:\n" + errors);
            }
        }

        [MenuItem("Carreta Joy/Gerar Windows")]
        public static void BuildWindows()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            Setup();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.familia.carretajoy");
            string outPath = Arg("-customBuildPath") ?? "build/StandaloneWindows64/CarretaJoy3D.exe";
            if (!outPath.EndsWith(".exe")) outPath = Path.Combine(outPath, "CarretaJoy3D.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            var opt = new BuildPlayerOptions
            {
                scenes = new[] { SCENE }, locationPathName = outPath,
                target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None
            };
            var s = BuildPipeline.BuildPlayer(opt).summary;
            Log($"Windows: {s.result}  erros: {s.totalErrors}  saída: {outPath}");
            if (s.result != BuildResult.Succeeded)
            {
                var errors = string.Join("\n", s.messages.Where(m => m.type == LogType.Error).Select(m => m.content));
                throw new Exception("Falha ao gerar o Windows: " + s.result + "\nErros:\n" + errors);
            }
        }

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        static void Log(string s) => Debug.Log("[CarretaJoy] " + s);
    }
}
