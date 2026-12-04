using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CarretaJoy.EditorTools
{
    /// <summary>
    /// Valida avatares Humanoid dos 9 personagens: bones obrigatórios, direção dos pés em world-space, altura e escala.
    /// Menu: Carreta Joy > Validar Avatares Humanoid
    /// </summary>
    public static class ValidateHumanoidAvatars
    {
        static readonly HumanBodyBones[] CoreBones = {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes
        };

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
                if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;

                var modelName = Path.GetFileNameWithoutExtension(path);
                var issues = ValidateModel(path, modelName);
                totalIssues += issues.Count;

                report.AppendLine($"--- {modelName} ({path}) ---");
                if (issues.Count == 0) report.AppendLine("  OK");
                else foreach (var iss in issues) report.AppendLine("  " + iss);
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
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null || mi.animationType != ModelImporterAnimationType.Human)
            {
                issues.Add($"Não é Humanoid (animationType={mi?.animationType})");
                return issues;
            }

            var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(path);
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                issues.Add($"Avatar inválido (isValid={avatar?.isValid}, isHuman={avatar?.isHuman})");
                return issues;
            }

            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null)
            {
                issues.Add("Não conseguiu carregar GameObject do FBX");
                return issues;
            }

            var inst = UnityEngine.Object.Instantiate(go);
            inst.hideFlags = HideFlags.HideAndDontSave;
            inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            inst.transform.localScale = Vector3.one;

            try
            {
                var animator = inst.GetComponentInChildren<Animator>();
                if (animator == null || animator.avatar == null)
                {
                    issues.Add("Sem Animator ou Avatar no modelo");
                    return issues;
                }

                var missingBones = new List<string>();
                foreach (var hb in CoreBones)
                {
                    if (animator.GetBoneTransform(hb) == null)
                        missingBones.Add(HumanTrait.BoneName[(int)hb]);
                }
                if (missingBones.Count > 0)
                    issues.Add($"Bones obrigatórios faltando ({missingBones.Count}): {string.Join(", ", missingBones)}");

                var lUp = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                var rUp = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                var lFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var rFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                var lToes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
                var rToes = animator.GetBoneTransform(HumanBodyBones.RightToes);
                var head = animator.GetBoneTransform(HumanBodyBones.Head);

                if (lUp != null && rUp != null && lFoot != null && rFoot != null && lToes != null && rToes != null)
                {
                    Vector3 rightAxis = rUp.position - lUp.position;
                    rightAxis.y = 0f;
                    Vector3 bodyFwd = Vector3.Cross(rightAxis.normalized, Vector3.up).normalized;

                    Vector3 lf = lToes.position - lFoot.position; lf.y = 0f;
                    Vector3 rf = rToes.position - rFoot.position; rf.y = 0f;
                    float lDot = lf.sqrMagnitude > 1e-6f ? Vector3.Dot(lf.normalized, bodyFwd) : 0f;
                    float rDot = rf.sqrMagnitude > 1e-6f ? Vector3.Dot(rf.normalized, bodyFwd) : 0f;

                    if (lDot < 0.5f) issues.Add($"LeftFoot virado em world-space (dot={lDot:F2})");
                    if (rDot < 0.5f) issues.Add($"RightFoot virado em world-space (dot={rDot:F2})");

                    float footYDiff = Mathf.Abs(lFoot.position.y - rFoot.position.y);
                    if (footYDiff > 0.04f)
                        issues.Add($"Pés muito desnivelados: LeftFoot.y={lFoot.position.y:F3} RightFoot.y={rFoot.position.y:F3} (diff={footYDiff:F3}m)");
                }

                if (head != null && lFoot != null)
                {
                    float height = head.position.y - lFoot.position.y;
                    if (height < 0.45f || height > 2.5f)
                        issues.Add($"Altura anômala (foot->head): {height:F2}m");
                }

                if (go.transform.localScale != Vector3.one)
                    issues.Add($"Scale do root não é (1,1,1): {go.transform.localScale}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inst);
            }

            return issues;
        }
    }
}