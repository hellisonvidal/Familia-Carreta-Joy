using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CarretaJoy.EditorTools
{
    /// <summary>
    /// Diagnóstico completo: lista TODOS os bones de cada personagem FBX.
    /// Menu: Carreta Joy > Diagnosticar Bones Personagens
    /// Gera Assets/BoneDiagnosisReport.txt com hierarquia completa.
    /// RODA NO CI TAMBÉM (log no build).
    /// </summary>
    public static class DiagnoseCharacterBones
    {
        static readonly string[] Characters = {
            "Arthur", "Afonso", "Chaves", "Fofao", "Chapolin", "Mascara", "Aranha", "Capitao", "Hulk"
        };

        [MenuItem("Carreta Joy/Diagnosticar Bones Personagens")]
        public static void Diagnose()
        {
            var report = new System.Text.StringBuilder();
            report.AppendLine("=== DIAGNÓSTICO COMPLETO DE BONES - 9 PERSONAGENS ===");
            report.AppendLine();

            foreach (var charName in Characters)
            {
                string fbxPath = $"Assets/Resources/Characters/{charName}/{charName}.fbx";
                if (!File.Exists(fbxPath))
                {
                    report.AppendLine($"--- {charName} ---");
                    report.AppendLine($"  FBX NÃO ENCONTRADO: {fbxPath}");
                    report.AppendLine();
                    continue;
                }

                // Força reimport para garantir dados atuais
                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);

                var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (go == null)
                {
                    report.AppendLine($"--- {charName} ---");
                    report.AppendLine($"  Falha ao carregar GameObject");
                    report.AppendLine();
                    continue;
                }

                report.AppendLine($"--- {charName} ({fbxPath}) ---");

                // 1. Todos Transforms (bones + mesh roots)
                var allTransforms = go.GetComponentsInChildren<Transform>();
                report.AppendLine($"  Total Transforms: {allTransforms.Length}");

                // 2. Bones (sem SkinnedMeshRenderer)
                var bones = allTransforms
                    .Where(t => t.GetComponent<SkinnedMeshRenderer>() == null)
                    .OrderBy(t => GetHierarchyPath(t))
                    .ToList();

                report.AppendLine($"  Bones (sem mesh): {bones.Count}");
                foreach (var b in bones)
                {
                    string path = GetHierarchyPath(b);
                    report.AppendLine($"    {path}  (pos={b.localPosition}, rot={b.localRotation.eulerAngles}, scale={b.localScale})");
                }

                // 3. SkinnedMeshRenderers (meshes)
                var renderers = allTransforms.Where(t => t.GetComponent<SkinnedMeshRenderer>() != null).ToList();
                report.AppendLine($"  Meshes: {renderers.Count}");
                foreach (var r in renderers)
                {
                    var smr = r.GetComponent<SkinnedMeshRenderer>();
                    report.AppendLine($"    {GetHierarchyPath(r)}: {smr.sharedMesh?.name}  bones={smr.bones?.Length ?? 0}");
                }

                // 4. Avatar atual (se Humanoid)
                var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mi != null && mi.animationType == ModelImporterAnimationType.Human)
                {
                    var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(fbxPath);
                    if (avatar != null && avatar.isValid && avatar.isHuman)
                    {
                        report.AppendLine($"  Avatar Humanoid: VÁLIDO");
                        var animator = go.GetComponentInChildren<Animator>();
                        if (animator != null && animator.avatar != null)
                        {
                            report.AppendLine("  Mapeamento Humanoid atual:");
                            foreach (HumanBodyBones hb in System.Enum.GetValues(typeof(HumanBodyBones)))
                            {
                                if (hb == HumanBodyBones.LastBone) continue;
                                string muscleName = HumanTrait.BoneName[(int)hb];
                                if (string.IsNullOrEmpty(muscleName)) continue;
                                var bone = animator.GetBoneTransform(hb);
                                if (bone != null)
                                    report.AppendLine($"    {muscleName} -> {GetHierarchyPath(bone)}");
                                else
                                    report.AppendLine($"    {muscleName} -> NÃO MAPEADO");
                            }
                        }
                    }
                    else
                    {
                        report.AppendLine($"  Avatar Humanoid: INVÁLIDO ou NÃO GERADO");
                    }
                }

                report.AppendLine();
            }

            string outPath = "Assets/BoneDiagnosisReport.txt";
            File.WriteAllText(outPath, report.ToString());
            AssetDatabase.Refresh();
            Debug.Log("Diagnóstico concluído. Relatório: " + outPath + "\n" + report);
            EditorUtility.RevealInFinder(outPath);
        }

        static string GetHierarchyPath(Transform t)
        {
            var parts = new List<string>();
            while (t != null)
            {
                parts.Add(t.name);
                t = t.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        /// <summary>
        /// Versão que roda no CI (log direto no console, sem arquivo)
        /// </summary>
        public static void LogDiagnosisToConsole()
        {
            foreach (var charName in Characters)
            {
                string fbxPath = $"Assets/Resources/Characters/{charName}/{charName}.fbx";
                if (!File.Exists(fbxPath)) continue;

                var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (go == null) continue;

                var bones = go.GetComponentsInChildren<Transform>()
                    .Where(t => t.GetComponent<SkinnedMeshRenderer>() == null)
                    .OrderBy(t => GetHierarchyPath(t))
                    .Select(t => GetHierarchyPath(t))
                    .ToList();

                Debug.Log($"[BoneDiagnosis] {charName} bones ({bones.Count}): {string.Join(" | ", bones)}");
            }
        }
    }
}