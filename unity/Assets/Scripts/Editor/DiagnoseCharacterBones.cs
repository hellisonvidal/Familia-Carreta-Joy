using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CarretaJoy.EditorTools
{
    /// <summary>
    /// Diagnóstico PROFUNDO de esqueletos: T-pose, rotações, curvas de animação, mapeamento Humanoid.
    /// Menu: Carreta Joy > Diagnosticar Esqueletos Completo
    /// RODA NO CI (log detalhado no build).
    /// Foco: pé esquerdo virado, pernas tortas, corpo torcido.
    /// </summary>
    public static class DiagnoseCharacterBones
    {
        static readonly string[] Characters = {
            "Arthur", "Afonso", "Chaves", "Fofao", "Chapolin", "Mascara", "Aranha", "Capitao", "Hulk"
        };

        static readonly string[] LegBones = {
            "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToes",
            "RightUpLeg", "RightLeg", "RightFoot", "RightToes"
        };

        static readonly string[] SpineBones = {
            "Hips", "Spine", "Spine1", "Spine2", "Neck", "Head"
        };

        static readonly string[] ArmBones = {
            "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
            "RightShoulder", "RightArm", "RightForeArm", "RightHand"
        };

        [MenuItem("Carreta Joy/Diagnosticar Esqueletos Completo")]
        public static void Diagnose()
        {
            var report = new StringBuilder();
            report.AppendLine("=== DIAGNÓSTICO PROFUNDO DE ESQUELETOS - 9 PERSONAGENS ===");
            report.AppendLine("Foco: pé esquerdo virado, pernas tortas, corpo torcido, mapeamento Humanoid");
            report.AppendLine();

            int totalIssues = 0;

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

                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);

                var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (go == null)
                {
                    report.AppendLine($"--- {charName} ---");
                    report.AppendLine($"  Falha ao carregar GameObject");
                    report.AppendLine();
                    continue;
                }

                var issues = new List<string>();
                report.AppendLine($"=== {charName} ({fbxPath}) ===");

                // 1. HIERARQUIA COMPLETA COM POS/ROT/SCALE
                var allTransforms = go.GetComponentsInChildren<Transform>();
                var bones = allTransforms
                    .Where(t => t.GetComponent<SkinnedMeshRenderer>() == null)
                    .OrderBy(t => GetHierarchyPath(t))
                    .ToList();

                report.AppendLine($"\n--- HIERARQUIA ({bones.Count} bones) ---");
                foreach (var b in bones)
                {
                    string path = GetHierarchyPath(b);
                    var rot = b.localRotation.eulerAngles;
                    var pos = b.localPosition;
                    var scale = b.localScale;
                    string flags = "";
                    if (Mathf.Abs(rot.x) > 10 || Mathf.Abs(rot.z) > 10) flags += " ⚠ROT_XZ";
                    if (Mathf.Abs(pos.x) > 0.5f || Mathf.Abs(pos.z) > 0.5f) flags += " ⚠POS_XZ";
                    if (scale != Vector3.one) flags += $" ⚠SCALE({scale.x:F2},{scale.y:F2},{scale.z:F2})";
                    report.AppendLine($"  {path,-45} pos=({pos.x:F3},{pos.y:F3},{pos.z:F3}) rot=({rot.x:F1},{rot.y:F1},{rot.z:F1}){flags}");
                }

                // 2. VERIFICAÇÃO T-POSE: PÉS (foco no pé esquerdo virado)
                var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mi != null && mi.animationType == ModelImporterAnimationType.Human)
                {
                    var animator = go.GetComponentInChildren<Animator>();
                    if (animator != null && animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman)
                    {
                        report.AppendLine("\n--- T-POSE: PÉS (LeftFoot vs RightFoot) ---");
                        CheckFootAlignment(animator, report, issues, charName);

                        report.AppendLine("\n--- T-POSE: PERNAS (UpLeg/Leg alinhamento) ---");
                        CheckLegAlignment(animator, report, issues, charName);

                        report.AppendLine("\n--- T-POSE: COLUNA/OMBROS (corpo torcido) ---");
                        CheckSpineAlignment(animator, report, issues, charName);

                        report.AppendLine("\n--- MAPEAMENTO HUMANOID COMPLETO ---");
                        CheckHumanoidMapping(animator, report, issues, charName);

                        // 3. ANIMAÇÕES: curvas que viram pés (In-Out, Twist)
                        report.AppendLine("\n--- ANIMAÇÕES: Curvas problemáticas (Run/Walk/Idle) ---");
                        CheckAnimationCurves(fbxPath, report, issues, charName);
                    }
                    else
                    {
                        issues.Add("Avatar Humanoid inválido ou não gerado");
                        report.AppendLine("  Avatar Humanoid: INVÁLIDO");
                    }
                }

                if (issues.Count > 0)
                {
                    report.AppendLine($"\n  ⚠ PROBLEMAS ENCONTRADOS ({issues.Count}):");
                    foreach (var iss in issues) report.AppendLine($"    - {iss}");
                    totalIssues += issues.Count;
                }
                else
                {
                    report.AppendLine("\n  ✓ SEM PROBLEMAS DETECTADOS");
                }

                report.AppendLine("\n" + new string('=', 80) + "\n");
            }

            report.AppendLine($"=== RESUMO: {totalIssues} problemas totais em {Characters.Length} personagens ===");

            string outPath = "Assets/SkeletonDiagnosisReport.txt";
            File.WriteAllText(outPath, report.ToString());
            AssetDatabase.Refresh();
            Debug.Log($"[SkeletonDiagnosis] Concluído. {totalIssues} problemas. Relatório: {outPath}\n{report}");
            EditorUtility.RevealInFinder(outPath);
        }

        // ---------- VERIFICAÇÕES ESPECÍFICAS ----------

        static void CheckFootAlignment(Animator animator, StringBuilder report, List<string> issues, string charName)
        {
            var leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var leftToes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
            var rightToes = animator.GetBoneTransform(HumanBodyBones.RightToes);
            var leftLeg = animator.GetBoneTransform(HumanBodyBones.LeftLeg);
            var rightLeg = animator.GetBoneTransform(HumanBodyBones.RightLeg);

            if (leftFoot != null && rightFoot != null)
            {
                var lfRot = leftFoot.localRotation.eulerAngles;
                var rfRot = rightFoot.localRotation.eulerAngles;
                var lfPos = leftFoot.position;
                var rfPos = rightFoot.position;

                report.AppendLine($"  LeftFoot:  pos=({lfPos.x:F3},{lfPos.y:F3},{lfPos.z:F3}) rot=({lfRot.x:F1},{lfRot.y:F1},{lfRot.z:F1})");
                report.AppendLine($"  RightFoot: pos=({rfPos.x:F3},{rfPos.y:F3},{rfPos.z:F3}) rot=({rfRot.x:F1},{rfRot.y:F1},{rfRot.z:F1})");

                // PÉ ESQUERDO VIRADO: rotação Y ~180° ou Z ~90° indica virado p/ trás ou lado
                if (Mathf.Abs(Mathf.DeltaAngle(lfRot.y, 180f)) < 30f || Mathf.Abs(lfRot.z) > 45f)
                {
                    string msg = $"PÉ ESQUERDO VIRADO: rotação anômala Y={lfRot.y:F1}° Z={lfRot.z:F1}° (esperado Y≈0°, Z≈0°)";
                    issues.Add(msg);
                    report.AppendLine($"  ⚠ {msg}");
                }

                // Pés nivelados no Y
                float footYDiff = Mathf.Abs(lfPos.y - rfPos.y);
                if (footYDiff > 0.02f)
                {
                    string msg = $"Pés desnivelados: LeftFoot.y={lfPos.y:F3} RightFoot.y={rfPos.y:F3} (diff={footYDiff:F3})";
                    issues.Add(msg);
                    report.AppendLine($"  ⚠ {msg}");
                }

                // Dedos
                if (leftToes != null && rightToes != null)
                {
                    var ltRot = leftToes.localRotation.eulerAngles;
                    var rtRot = rightToes.localRotation.eulerAngles;
                    report.AppendLine($"  LeftToes:  rot=({ltRot.x:F1},{ltRot.y:F1},{ltRot.z:F1})");
                    report.AppendLine($"  RightToes: rot=({rtRot.x:F1},{rtRot.y:F1},{rtRot.z:F1})");
                    if (Mathf.Abs(Mathf.DeltaAngle(ltRot.y, 180f)) < 30f || Mathf.Abs(ltRot.z) > 45f)
                    {
                        issues.Add($"LeftToes virados: Y={ltRot.y:F1}° Z={ltRot.z:F1}°");
                    }
                }

                // Relação Leg->Foot (joelho-tornozelo)
                if (leftLeg != null)
                {
                    var llRot = leftLeg.localRotation.eulerAngles;
                    report.AppendLine($"  LeftLeg:   rot=({llRot.x:F1},{llRot.y:F1},{llRot.z:F1})");
                    if (Mathf.Abs(llRot.z) > 15f) issues.Add($"LeftLeg roll Z={llRot.z:F1}° (perna torta)");
                }
                if (rightLeg != null)
                {
                    var rlRot = rightLeg.localRotation.eulerAngles;
                    report.AppendLine($"  RightLeg:  rot=({rlRot.x:F1},{rlRot.y:F1},{rlRot.z:F1})");
                    if (Mathf.Abs(rlRot.z) > 15f) issues.Add($"RightLeg roll Z={rlRot.z:F1}° (perna torta)");
                }
            }
            else
            {
                issues.Add("LeftFoot ou RightFoot não mapeados no Humanoid");
            }
        }

        static void CheckLegAlignment(Animator animator, StringBuilder report, List<string> issues, string charName)
        {
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var leftUpLeg = animator.GetBoneTransform(HumanBodyBones.LeftUpLeg);
            var rightUpLeg = animator.GetBoneTransform(HumanBodyBones.RightUpLeg);
            var leftLeg = animator.GetBoneTransform(HumanBodyBones.LeftLeg);
            var rightLeg = animator.GetBoneTransform(HumanBodyBones.RightLeg);

            if (hips != null && leftUpLeg != null && rightUpLeg != null)
            {
                // UpLegs devem estar simétricos em X (largura do quadril)
                float leftX = leftUpLeg.position.x - hips.position.x;
                float rightX = rightUpLeg.position.x - hips.position.x;
                report.AppendLine($"  Hips->LeftUpLeg X offset:  {leftX:F3}m");
                report.AppendLine($"  Hips->RightUpLeg X offset: {rightX:F3}m");
                if (Mathf.Abs(Mathf.Abs(leftX) - Mathf.Abs(rightX)) > 0.02f)
                    issues.Add($"Quadril assimétrico: LeftUpLeg X={leftX:F3} RightUpLeg X={rightX:F3}");

                // Rotação dos UpLegs (roll)
                var lupRot = leftUpLeg.localRotation.eulerAngles;
                var rupRot = rightUpLeg.localRotation.eulerAngles;
                report.AppendLine($"  LeftUpLeg  rot=({lupRot.x:F1},{lupRot.y:F1},{lupRot.z:F1})");
                report.AppendLine($"  RightUpLeg rot=({rupRot.x:F1},{rupRot.y:F1},{rupRot.z:F1})");
                if (Mathf.Abs(lupRot.z) > 10f) issues.Add($"LeftUpLeg roll Z={lupRot.z:F1}°");
                if (Mathf.Abs(rupRot.z) > 10f) issues.Add($"RightUpLeg roll Z={rupRot.z:F1}°");
            }

            // Joelhos (Leg) - devem apontar para frente (Y≈0, Z≈0)
            if (leftLeg != null && rightLeg != null)
            {
                var llRot = leftLeg.localRotation.eulerAngles;
                var rlRot = rightLeg.localRotation.eulerAngles;
                report.AppendLine($"  LeftLeg  rot=({llRot.x:F1},{llRot.y:F1},{llRot.z:F1})");
                report.AppendLine($"  RightLeg rot=({rlRot.x:F1},{rlRot.y:F1},{rlRot.z:F1})");
                if (Mathf.Abs(llRot.z) > 10f) issues.Add($"LeftLeg roll Z={llRot.z:F1}° (joelho virado)");
                if (Mathf.Abs(rlRot.z) > 10f) issues.Add($"RightLeg roll Z={rlRot.z:F1}° (joelho virado)");
            }
        }

        static void CheckSpineAlignment(Animator animator, StringBuilder report, List<string> issues, string charName)
        {
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            var spine1 = animator.GetBoneTransform(HumanBodyBones.Spine1);
            var spine2 = animator.GetBoneTransform(HumanBodyBones.Spine2);
            var neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var leftShoulder = animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
            var rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightShoulder);

            var spineBones = new (string, Transform)[] {
                ("Hips", hips), ("Spine", spine), ("Spine1", spine1), ("Spine2", spine2), ("Neck", neck), ("Head", head)
            };

            report.AppendLine("  Coluna (rotação local):");
            foreach (var (name, bone) in spineBones)
            {
                if (bone != null)
                {
                    var rot = bone.localRotation.eulerAngles;
                    report.AppendLine($"    {name,-8} rot=({rot.x:F1},{rot.y:F1},{rot.z:F1})");
                    if (Mathf.Abs(rot.z) > 10f) issues.Add($"Spine {name} roll Z={rot.z:F1}° (torção lateral)");
                    if (Mathf.Abs(rot.x) > 15f && name != "Head") issues.Add($"Spine {name} pitch X={rot.x:F1}°");
                }
            }

            // Ombros - devem ser simétricos
            if (leftShoulder != null && rightShoulder != null)
            {
                var lsRot = leftShoulder.localRotation.eulerAngles;
                var rsRot = rightShoulder.localRotation.eulerAngles;
                var lsPos = leftShoulder.position;
                var rsPos = rightShoulder.position;
                report.AppendLine($"  LeftShoulder  pos=({lsPos.x:F3},{lsPos.y:F3},{lsPos.z:F3}) rot=({lsRot.x:F1},{lsRot.y:F1},{lsRot.z:F1})");
                report.AppendLine($"  RightShoulder pos=({rsPos.x:F3},{rsPos.y:F3},{rsPos.z:F3}) rot=({rsRot.x:F1},{rsRot.y:F1},{rsRot.z:F1})");

                float shoulderWidth = Mathf.Abs(lsPos.x - rsPos.x);
                report.AppendLine($"  Largura ombros: {shoulderWidth:F3}m");
                if (shoulderWidth < 0.15f || shoulderWidth > 0.5f)
                    issues.Add($"Largura ombros anômala: {shoulderWidth:F3}m");
            }
        }

        static void CheckHumanoidMapping(Animator animator, StringBuilder report, List<string> issues, string charName)
        {
            int mapped = 0, missing = 0;
            var missingList = new List<string>();

            foreach (HumanBodyBones hb in System.Enum.GetValues(typeof(HumanBodyBones)))
            {
                if (hb == HumanBodyBones.LastBone) continue;
                string muscleName = HumanTrait.BoneName[(int)hb];
                if (string.IsNullOrEmpty(muscleName)) continue;

                var bone = animator.GetBoneTransform(hb);
                if (bone != null)
                {
                    mapped++;
                    var rot = bone.localRotation.eulerAngles;
                    if (LegBones.Contains(muscleName) && (Mathf.Abs(rot.z) > 15f || Mathf.Abs(rot.x) > 45f))
                    {
                        report.AppendLine($"  ⚠ {muscleName} -> {GetHierarchyPath(bone)} rot=({rot.x:F1},{rot.y:F1},{rot.z:F1})");
                    }
                    else
                    {
                        report.AppendLine($"  ✓ {muscleName} -> {GetHierarchyPath(bone)}");
                    }
                }
                else
                {
                    missing++;
                    missingList.Add(muscleName);
                }
            }

            if (missing > 0)
            {
                issues.Add($"{missing} bones Humanoid não mapeados: {string.Join(", ", missingList.Take(10))}{(missing > 10 ? "..." : "")}");
                report.AppendLine($"  ⚠ FALTANDO ({missing}): {string.Join(", ", missingList)}");
            }

            report.AppendLine($"\n  Resumo: {mapped} mapeados, {missing} faltando");
        }

        static void CheckAnimationCurves(string fbxPath, StringBuilder report, List<string> issues, string charName)
        {
            // Verifica animações na mesma pasta do personagem ou em Resources/Animations
            var animDir = "Assets/Resources/Animations";
            if (!AssetDatabase.IsValidFolder(animDir)) return;

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { animDir }))
            {
                var animPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!animPath.EndsWith(".fbx")) continue;

                var animName = Path.GetFileNameWithoutExtension(animPath);
                // Só verifica animações de locomoção principais
                if (!(animName.Contains("Run") || animName.Contains("Walk") || animName.Contains("Idle") || animName.Contains("Passeio") || animName.Contains("Sprint")))
                    continue;

                var mi = AssetImporter.GetAtPath(animPath) as ModelImporter;
                if (mi == null || mi.animationType != ModelImporterAnimationType.Human) continue;

                var clips = mi.defaultClipAnimations;
                foreach (var clip in clips)
                {
                    var curveBindings = AnimationUtility.GetCurveBindings(clip.clip);
                    foreach (var binding in curveBindings)
                    {
                        // Procura curvas que afetam rotação dos pés (In-Out, Twist, FootRotation)
                        string prop = binding.propertyName.ToLower();
                        if (prop.Contains("leftfoot") || prop.Contains("rightfoot") || prop.Contains("lefttoes") || prop.Contains("righttoes"))
                        {
                            if (prop.Contains("rotation") || prop.Contains("euler") || prop.Contains("in-out") || prop.Contains("twist"))
                            {
                                var curve = AnimationUtility.GetEditorCurve(clip.clip, binding);
                                if (curve != null && curve.length > 0)
                                {
                                    float maxVal = float.MinValue, minVal = float.MaxValue;
                                    foreach (var k in curve.keys)
                                    {
                                        maxVal = Mathf.Max(maxVal, k.value);
                                        minVal = Mathf.Min(minVal, k.value);
                                    }
                                    if (Mathf.Abs(maxVal) > 10f || Mathf.Abs(minVal) > 10f)
                                    {
                                        string msg = $"Animação '{animName}' curva '{binding.propertyName}' range=[{minVal:F1},{maxVal:F1}] - PODE VIRAR PÉ";
                                        issues.Add(msg);
                                        report.AppendLine($"  ⚠ {msg}");
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        // ---------- UTILITÁRIOS ----------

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
        /// Versão resumida para CI - loga apenas problemas críticos
        /// </summary>
        public static void LogDiagnosisToConsole()
        {
            int totalIssues = 0;

            foreach (var charName in Characters)
            {
                string fbxPath = $"Assets/Resources/Characters/{charName}/{charName}.fbx";
                if (!File.Exists(fbxPath)) continue;

                var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (go == null) continue;

                var animator = go.GetComponentInChildren<Animator>();
                if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman) continue;

                var charIssues = new List<string>();

                // Check pé esquerdo virado (crítico)
                var leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                if (leftFoot != null)
                {
                    var rot = leftFoot.localRotation.eulerAngles;
                    if (Mathf.Abs(Mathf.DeltaAngle(rot.y, 180f)) < 30f || Mathf.Abs(rot.z) > 45f)
                    {
                        charIssues.Add($"LeftFoot virado Y={rot.y:F1} Z={rot.z:F1}");
                    }
                }

                // Check perna torta (roll Z)
                foreach (var hbName in LegBones)
                {
                    var hb = (HumanBodyBones)System.Enum.Parse(typeof(HumanBodyBones), hbName);
                    var bone = animator.GetBoneTransform(hb);
                    if (bone != null)
                    {
                        var rot = bone.localRotation.eulerAngles;
                        if (Mathf.Abs(rot.z) > 15f)
                            charIssues.Add($"{hbName} roll Z={rot.z:F1}");
                    }
                }

                if (charIssues.Count > 0)
                {
                    Debug.LogWarning($"[SkeletonDiagnosis] {charName}: {string.Join(" | ", charIssues)}");
                    totalIssues += charIssues.Count;
                }
                else
                {
                    Debug.Log($"[SkeletonDiagnosis] {charName}: OK");
                }
            }

            Debug.Log($"[SkeletonDiagnosis] Total: {totalIssues} problemas críticos em {Characters.Length} personagens");
        }
    }
}