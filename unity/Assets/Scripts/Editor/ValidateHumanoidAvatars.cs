using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CarretaJoy.EditorTools
{
    /// <summary>
    /// Valida avatares Humanoid dos 9 personagens: bones obrigatórios, roll, T-pose, escala.
    /// Menu: Carreta Joy > Validar Avatares Humanoid
    /// </summary>
    public static class ValidateHumanoidAvatars
    {
        static readonly string[] RequiredBones = {
            "Hips", "Spine", "Spine1", "Spine2", "Neck", "Head",
            "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand", "LeftHandThumb1", "LeftHandThumb2", "LeftHandThumb3",
            "LeftHandIndex1", "LeftHandIndex2", "LeftHandIndex3",
            "LeftHandMiddle1", "LeftHandMiddle2", "LeftHandMiddle3",
            "LeftHandRing1", "LeftHandRing2", "LeftHandRing3",
            "LeftHandPinky1", "LeftHandPinky2", "LeftHandPinky3",
            "RightShoulder", "RightArm", "RightForeArm", "RightHand", "RightHandThumb1", "RightHandThumb2", "RightHandThumb3",
            "RightHandIndex1", "RightHandIndex2", "RightHandIndex3",
            "RightHandMiddle1", "RightHandMiddle2", "RightHandMiddle3",
            "RightHandRing1", "RightHandRing2", "RightHandRing3",
            "RightHandPinky1", "RightHandPinky2", "RightHandPinky3",
            "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToes",
            "RightUpLeg", "RightLeg", "RightFoot", "RightToes"
        };

        static readonly string[] LegBones = { "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToes", "RightUpLeg", "RightLeg", "RightFoot", "RightToes" };

        [MenuItem("Carreta Joy/Validar Avatares Humanoid")]
        public static void Validate()
        {
            var charsDir = "Assets/Resources/Characters";
            if (!AssetDatabase.IsValidFolder(charsDir))
            {
                Debug.LogError("Pasta " + charsDir + " não existe");
                return;
            }

            var report = new System.Text.StringBuilder();
            report.AppendLine("=== VALIDAÇÃO HUMANOID AVATARS ===");
            report.AppendLine();

            int totalIssues = 0;

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { charsDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx")) continue;

                var modelName = Path.GetFileNameWithoutExtension(path);
                var issues = ValidateModel(path, modelName);
                totalIssues += issues.Count;

                report.AppendLine($"--- {modelName} ({path}) ---");
                if (issues.Count == 0)
                {
                    report.AppendLine("  OK");
                }
                else
                {
                    foreach (var iss in issues) report.AppendLine("  " + iss);
                }
                report.AppendLine();
            }

            report.AppendLine($"Total de problemas: {totalIssues}");
            string outPath = "Assets/ValidateHumanoidReport.txt";
            File.WriteAllText(outPath, report.ToString());
            AssetDatabase.Refresh();
            Debug.Log("Validação concluída. Relatório: " + outPath + "\n" + report);
            EditorUtility.RevealInFinder(outPath);
        }

        static List<string> ValidateModel(string path, string modelName)
        {
            var issues = new List<string>();

            // 1. Importar/Reimportar para garantir avatar atualizado
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null || mi.animationType != ModelImporterAnimationType.Human)
            {
                issues.Add($"Não é Humanoid (animationType={mi?.animationType})");
                return issues;
            }

            // 2. Verificar se avatar foi gerado
            var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(path);
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                issues.Add("Avatar não gerado ou inválido (isValid=" + (avatar?.isValid) + ", isHuman=" + (avatar?.isHuman) + ")");
                return issues;
            }

            // 3. Carregar o modelo e inspecionar bones
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null)
            {
                issues.Add("Não conseguiu carregar GameObject do FBX");
                return issues;
            }

            var animator = go.GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null)
            {
                issues.Add("Sem Animator ou Avatar no modelo");
                return issues;
            }

            // 4. Verificar mapeamento dos bones obrigatórios
            var missingBones = new List<string>();
            var wrongRotation = new List<string>();

            foreach (HumanBodyBones hb in System.Enum.GetValues(typeof(HumanBodyBones)))
            {
                if (hb == HumanBodyBones.LastBone) continue;
                string muscleName = HumanTrait.BoneName[(int)hb];
                if (string.IsNullOrEmpty(muscleName)) continue;

                var bone = animator.GetBoneTransform(hb);
                if (bone == null)
                {
                    missingBones.Add(muscleName);
                }
                else
                {
                    // Checar roll dos ossos da perna (aproximado: eixo Y do osso deve apontar para frente/baixo)
                    if (LegBones.Contains(muscleName))
                    {
                        var localRot = bone.localRotation;
                        // Heurística: se o osso tem rotação local extrema no X/Z, roll pode estar errado
                        if (Mathf.Abs(localRot.eulerAngles.x) > 45f || Mathf.Abs(localRot.eulerAngles.z) > 45f)
                        {
                            wrongRotation.Add($"{muscleName} (localRot={localRot.eulerAngles})");
                        }
                    }
                }
            }

            if (missingBones.Count > 0)
                issues.Add($"Bones faltando ({missingBones.Count}): {string.Join(", ", missingBones)}");

            if (wrongRotation.Count > 0)
                issues.Add($"Possível roll errado nas pernas: {string.Join("; ", wrongRotation)}");

            // 5. Verificar T-pose: pés no Y=0, braços esticados, pernas paralelas
            var leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var head = animator.GetBoneTransform(HumanBodyBones.Head);

            if (leftFoot != null && rightFoot != null)
            {
                float footYDiff = Mathf.Abs(leftFoot.position.y - rightFoot.position.y);
                if (footYDiff > 0.02f) // 2cm de diferença
                    issues.Add($"Pés desnivelados no T-pose: LeftFoot.y={leftFoot.position.y:F3} RightFoot.y={rightFoot.position.y:F3} (diff={footYDiff:F3})");
            }

            if (hips != null && head != null)
            {
                float height = head.position.y - hips.position.y;
                if (height < 1.0f || height > 2.5f)
                    issues.Add($"Altura estranha (hips->head): {height:F2}m");
            }

            // 6. Verificar escala
            if (go.transform.localScale != Vector3.one)
                issues.Add($"Scale do root não é (1,1,1): {go.transform.localScale}");

            // 7. Verificar se há bones extras não mapeados (comum em modelos Mixamo)
            var allBones = go.GetComponentsInChildren<Transform>().Where(t => t.GetComponent<SkinnedMeshRenderer>() == null).ToList();
            var mappedBones = new HashSet<Transform>();
            foreach (HumanBodyBones hb in System.Enum.GetValues(typeof(HumanBodyBones)))
            {
                if (hb == HumanBodyBones.LastBone) continue;
                var b = animator.GetBoneTransform(hb);
                if (b != null) mappedBones.Add(b);
            }
            var unmapped = allBones.Where(b => !mappedBones.Contains(b) && b.childCount > 0).ToList();
            if (unmapped.Count > 0)
            {
                var names = unmapped.Select(b => b.name).Take(10);
                issues.Add($"Bones não mapeados no Humanoid (podem causar deformação): {string.Join(", ", names)}{(unmapped.Count > 10 ? "..." : "")}");
            }

            return issues;
        }
    }
}