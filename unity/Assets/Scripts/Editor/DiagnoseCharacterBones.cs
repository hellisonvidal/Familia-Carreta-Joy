using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CarretaJoy.EditorTools
{
    /// <summary>
    /// Diagnóstico real (world-space + HumanPoseHandler + PlayableGraph retargeting) dos 9 personagens,
    /// das pessoas da cidade e das animações Humanoid.
    /// Menu: Carreta Joy > Diagnosticar Esqueletos Completo
    /// RODA NO CI (retorna quantidade de erros críticos; Builder.Setup aborta se > 0).
    /// Compatível com Unity 6 (6000.3.28f1).
    /// </summary>
    public static class DiagnoseCharacterBones
    {
        static readonly string[] Characters = {
            "Arthur", "Afonso", "Chaves", "Fofao", "Chapolin", "Mascara", "Aranha", "Capitao", "Hulk"
        };

        static readonly HumanBodyBones[] CoreRequiredBones = {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes
        };

        static readonly string[] TestClipPaths = {
            "Assets/Resources/Animations/Idle.fbx",
            "Assets/Resources/Animations/Walk.fbx",
            "Assets/Resources/Animations/Run.fbx",
            "Assets/Resources/Animations/Livres/Agachado_Loop.fbx",
            "Assets/Resources/Animations/Danca_Gangnam.fbx"
        };

        [MenuItem("Carreta Joy/Diagnosticar Esqueletos Completo")]
        public static void Diagnose()
        {
            var report = new StringBuilder();
            int critical = RunDiagnosis(report, verbose: true);
            string outPath = "Assets/SkeletonDiagnosisReport.txt";
            File.WriteAllText(outPath, report.ToString());
            AssetDatabase.Refresh();
            Debug.Log($"[SkeletonDiagnosis] Concluído. {critical} erro(s) crítico(s). Relatório: {outPath}\n{report}");
            EditorUtility.RevealInFinder(outPath);
        }

        /// <summary>
        /// Versão para CI: valida todos os 9 personagens (world-space, neutral HumanPose, retargeting de animações),
        /// pessoas e todos os FBXs de animação. Retorna o total de erros críticos.
        /// </summary>
        public static int LogDiagnosisToConsole()
        {
            var report = new StringBuilder();
            int critical = RunDiagnosis(report, verbose: false);
            Debug.Log(report.ToString());
            return critical;
        }

        static int RunDiagnosis(StringBuilder report, bool verbose)
        {
            report.AppendLine("=== [SkeletonDiagnosis] VALIDAÇÃO REAL (WORLD-SPACE + HUMANPOSE + RETARGETING) ===");
            int totalCritical = 0;

            var testClips = new List<(string name, AnimationClip clip)>();
            foreach (var p in TestClipPaths)
            {
                var clip = LoadFirstClip(p);
                if (clip != null) testClips.Add((Path.GetFileNameWithoutExtension(p), clip));
            }

            foreach (var charName in Characters)
            {
                string fbxPath = $"Assets/Resources/Characters/{charName}/{charName}.fbx";
                if (!File.Exists(fbxPath))
                {
                    report.AppendLine($"[SkeletonDiagnosis] ERRO {charName}: FBX não encontrado em {fbxPath}");
                    totalCritical++;
                    continue;
                }

                var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (go == null)
                {
                    report.AppendLine($"[SkeletonDiagnosis] ERRO {charName}: Falha ao carregar GameObject");
                    totalCritical++;
                    continue;
                }

                var issues = new List<string>();
                var notes = new List<string>();

                var inst = UnityEngine.Object.Instantiate(go);
                inst.hideFlags = HideFlags.HideAndDontSave;
                inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                inst.transform.localScale = Vector3.one;

                try
                {
                    var animator = inst.GetComponentInChildren<Animator>();
                    if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                    {
                        issues.Add("Avatar Humanoid inválido ou ausente");
                    }
                    else
                    {
                        // 1. Verificar 21 bones obrigatórios (incluindo LeftToes/RightToes)
                        var missing = new List<string>();
                        foreach (var hb in CoreRequiredBones)
                        {
                            if (animator.GetBoneTransform(hb) == null)
                                missing.Add(HumanTrait.BoneName[(int)hb]);
                        }
                        if (missing.Count > 0)
                            issues.Add($"Bones faltando: {string.Join(",", missing)}");

                        // 2. Verificar T-pose rest em world-space
                        CheckWorldPose(animator, "Rest", expectForwardZ: true, minFootDot: 0.5f, issues, notes);

                        // 3. Teste real do HumanPoseHandler (round-trip da T-pose pelo Avatar detecta inversão de preQ/postQ!)
                        try
                        {
                            using (var handler = new HumanPoseHandler(animator.avatar, inst.transform))
                            {
                                var pose = new HumanPose();
                                handler.GetHumanPose(ref pose);
                                if (pose.muscles != null && pose.muscles.Length > 0)
                                {
                                    handler.SetHumanPose(ref pose);
                                    CheckWorldPose(animator, "HumanPoseRT", expectForwardZ: false, minFootDot: 0.45f, issues, notes);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            issues.Add($"HumanPoseHandler falhou: {ex.Message}");
                        }

                        // 4. Teste real de retargeting via PlayableGraph nas animações principais
                        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        animator.applyRootMotion = false;
                        foreach (var (clipName, clip) in testClips)
                        {
                            var (avgL, avgR, yawL, yawR, frameLog) = SampleClipFootAlignment(animator, clip, 8, logFrames: charName == "Arthur" && clipName == "Run");
                            notes.Add($"{clipName}(L={avgL:F2}/{yawL:+0;-0}°,R={avgR:F2}/{yawR:+0;-0}°)");
                            if (!string.IsNullOrEmpty(frameLog))
                                report.AppendLine($"[SkeletonDiagnosis] {charName} {clipName} frames: {frameLog}");
                            // Idle precisa apontar claramente para frente; Walk/Run/Agachado positivos; Gangnam (base aberta) nunca para trás
                            float thresh = clipName == "Idle" ? 0.35f : clipName == "Danca_Gangnam" ? -0.25f : 0.15f;
                            if (avgL < thresh || avgR < thresh)
                                issues.Add($"Retarget {clipName} pés tortos/invertidos (avgL={avgL:F2}/{yawL:+0;-0}°, avgR={avgR:F2}/{yawR:+0;-0}°)");
                            if ((clipName == "Run" || clipName == "Walk" || clipName == "Idle") && (Mathf.Abs(yawL) > 18f || Mathf.Abs(yawR) > 18f))
                                issues.Add($"Retarget {clipName} pé virado lateralmente (yawL={yawL:+0.0;-0.0}°, yawR={yawR:+0.0;-0.0}°)");
                        }

                        if (verbose)
                        {
                            AppendBoneSummary(animator, report);
                        }
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(inst);
                }

                if (issues.Count > 0)
                {
                    totalCritical += issues.Count;
                    string line = $"[SkeletonDiagnosis] ERRO {charName}: {string.Join(" | ", issues)}  [{string.Join(" ", notes)}]";
                    report.AppendLine(line);
                    Debug.LogError(line);
                }
                else
                {
                    report.AppendLine($"[SkeletonDiagnosis] OK   {charName}: {string.Join(" ", notes)}");
                }
            }

            // 5. Validar People/*.fbx (Quaternius — T-pose +Z, 21 bones, HumanPoseHandler e retargeting)
            if (AssetDatabase.IsValidFolder("Assets/Resources/People"))
            {
                int peopleOk = 0;
                foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/People" }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(guid);
                    if (!p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                    string pName = Path.GetFileNameWithoutExtension(p);
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    var av = AssetDatabase.LoadAssetAtPath<Avatar>(p);
                    if (go == null || av == null || !av.isValid || !av.isHuman)
                    {
                        totalCritical++;
                        string line = $"[SkeletonDiagnosis] ERRO People {pName}: Avatar Humanoid inválido";
                        report.AppendLine(line);
                        Debug.LogError(line);
                        continue;
                    }
                    var pIssues = new List<string>();
                    var pNotes = new List<string>();
                    var inst = UnityEngine.Object.Instantiate(go);
                    inst.hideFlags = HideFlags.HideAndDontSave;
                    inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    inst.transform.localScale = Vector3.one;
                    try
                    {
                        var an = inst.GetComponentInChildren<Animator>();
                        if (an == null || an.avatar == null) pIssues.Add("Sem Animator/Avatar");
                        else
                        {
                            var missing = new List<string>();
                            foreach (var hb in CoreRequiredBones)
                                if (an.GetBoneTransform(hb) == null) missing.Add(HumanTrait.BoneName[(int)hb]);
                            if (missing.Count > 0) pIssues.Add($"Bones faltando: {string.Join(",", missing)}");
                            CheckWorldPose(an, "Rest", expectForwardZ: true, minFootDot: 0.5f, pIssues, pNotes);
                            using (var handler = new HumanPoseHandler(an.avatar, inst.transform))
                            {
                                var pose = new HumanPose();
                                handler.GetHumanPose(ref pose);
                                if (pose.muscles != null && pose.muscles.Length > 0)
                                {
                                    handler.SetHumanPose(ref pose);
                                    CheckWorldPose(an, "HumanPoseRT", expectForwardZ: false, minFootDot: 0.45f, pIssues, pNotes);
                                }
                            }
                            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                            an.applyRootMotion = false;
                            foreach (var (clipName, clip) in testClips)
                            {
                                if (clipName == "Agachado_Loop") continue;
                                var (avgL, avgR, yawL, yawR, _) = SampleClipFootAlignment(an, clip, 6, logFrames: false);
                                float thresh = clipName == "Idle" ? 0.35f : clipName == "Danca_Gangnam" ? -0.25f : 0.15f;
                                if (avgL < thresh || avgR < thresh)
                                    pIssues.Add($"Retarget {clipName} pés tortos (avgL={avgL:F2}, avgR={avgR:F2})");
                            }
                        }
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(inst);
                    }
                    if (pIssues.Count > 0)
                    {
                        totalCritical += pIssues.Count;
                        string line = $"[SkeletonDiagnosis] ERRO People {pName}: {string.Join(" | ", pIssues)}";
                        report.AppendLine(line);
                        Debug.LogError(line);
                    }
                    else
                    {
                        peopleOk++;
                        report.AppendLine($"[SkeletonDiagnosis] OK   People {pName}: {string.Join(" ", pNotes)}");
                    }
                }
                report.AppendLine($"[SkeletonDiagnosis] People: {peopleOk} avatares Humanoid válidos e verificados em retargeting");
            }

            // 6. Validar todos os FBXs em Assets/Resources/Animations
            if (AssetDatabase.IsValidFolder("Assets/Resources/Animations"))
            {
                int animOk = 0;
                int copiedCount = 0;
                foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/Animations" }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(guid);
                    if (!p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                    var mi = AssetImporter.GetAtPath(p) as ModelImporter;
                    bool isCopy = mi != null && mi.avatarSetup == ModelImporterAvatarSetup.CopyFromOther;
                    var av = isCopy ? mi.sourceAvatar : AssetDatabase.LoadAssetAtPath<Avatar>(p);
                    var clip = LoadFirstClip(p);
                    if (isCopy && av != null) copiedCount++;
                    if (p.EndsWith("/Run.fbx", StringComparison.OrdinalIgnoreCase))
                        report.AppendLine($"[SkeletonDiagnosis] Run.fbx avatarSetup={mi?.avatarSetup} avatar={(av != null ? av.name : "null")} valid={av != null && av.isValid && av.isHuman}");
                    if (av == null || !av.isValid || !av.isHuman || clip == null)
                    {
                        totalCritical++;
                        string line = $"[SkeletonDiagnosis] ERRO Anim {p}: avatarSetup={mi?.avatarSetup} avatarValid={av != null && av.isValid && av.isHuman} clip={(clip != null ? clip.name : "null")}";
                        report.AppendLine(line);
                        Debug.LogError(line);
                    }
                    else animOk++;
                }
                report.AppendLine($"[SkeletonDiagnosis] Animations: {animOk} clipes/avatares Humanoid válidos ({copiedCount} usando T-pose Avatar dedicado)");
            }

            report.AppendLine($"[SkeletonDiagnosis] Total: {totalCritical} erro(s) crítico(s) em {Characters.Length} personagens");
            return totalCritical;
        }

        static void CheckWorldPose(Animator animator, string stage, bool expectForwardZ, float minFootDot, List<string> issues, List<string> notes)
        {
            var lUp = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            var rUp = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            var lFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var lToes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
            var rToes = animator.GetBoneTransform(HumanBodyBones.RightToes);
            if (lUp == null || rUp == null || lFoot == null || rFoot == null || lToes == null || rToes == null) return;

            Vector3 rightAxis = rUp.position - lUp.position;
            rightAxis.y = 0f;
            if (rightAxis.sqrMagnitude < 1e-6f) { issues.Add($"{stage}: quadril degenerado"); return; }
            rightAxis.Normalize();

            // Unity (sistema mão esquerda): Cross(right, up) = forward (+Z quando right = +X)
            Vector3 bodyFwd = Vector3.Cross(rightAxis, Vector3.up).normalized;

            if (expectForwardZ && bodyFwd.z < 0.8f)
                issues.Add($"{stage}: corpo não está virado para +Z (fwd={bodyFwd})");

            float lDot = FlatDot(lToes.position - lFoot.position, bodyFwd);
            float rDot = FlatDot(rToes.position - rFoot.position, bodyFwd);
            // Ângulo assinado: + para fora, - para dentro (pigeon-toed)
            float lYaw = SignedOutYaw(lToes.position - lFoot.position, bodyFwd, -rightAxis);
            float rYaw = SignedOutYaw(rToes.position - rFoot.position, bodyFwd, rightAxis);
            notes.Add($"{stage}(L={lDot:F2}/{lYaw:+0;-0}°,R={rDot:F2}/{rYaw:+0;-0}°)");

            if (lDot < minFootDot)
                issues.Add($"{stage}: pé esquerdo virado (dot={lDot:F2} < {minFootDot:F2}, yaw={lYaw:+0.0;-0.0}°)");
            if (rDot < minFootDot)
                issues.Add($"{stage}: pé direito virado (dot={rDot:F2} < {minFootDot:F2}, yaw={rYaw:+0.0;-0.0}°)");

            if (expectForwardZ)
            {
                float hipYaw = Mathf.Abs(SignedOutYaw(bodyFwd, Vector3.forward, Vector3.right));
                if (hipYaw > 5f)
                    issues.Add($"{stage}: quadril torto em yaw ({hipYaw:F1}° > 5°)");

                float ankleDy = Mathf.Abs(lFoot.position.y - rFoot.position.y);
                if (ankleDy > 0.015f)
                    issues.Add($"{stage}: tornozelos desnivelados (diff={ankleDy:F3}m > 0.015m)");

                var lArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                var rArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var lElb = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                var rElb = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                if (lArm != null && rArm != null && lElb != null && rElb != null)
                {
                    float lLen = Vector3.Distance(lArm.position, lElb.position);
                    float rLen = Vector3.Distance(rArm.position, rElb.position);
                    float maxLen = Mathf.Max(0.05f, Mathf.Max(lLen, rLen));
                    float armDiff = Mathf.Abs(lLen - rLen) / maxLen;
                    if (armDiff > 0.15f)
                        issues.Add($"{stage}: braços assimétricos (L={lLen:F3}m R={rLen:F3}m, diff={armDiff * 100f:F0}%)");
                }
            }
        }

        static (float avgL, float avgR, float yawL, float yawR, string frameLog) SampleClipFootAlignment(Animator animator, AnimationClip clip, int samples, bool logFrames = false)
        {
            var graph = PlayableGraph.Create("Diag_" + clip.name);
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var output = AnimationPlayableOutput.Create(graph, "out", animator);
                var playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetApplyFootIK(false);
                output.SetSourcePlayable(playable);

                var lUp = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                var rUp = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                var lFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var rFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                var lToes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
                var rToes = animator.GetBoneTransform(HumanBodyBones.RightToes);
                var lSh = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                var rSh = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                if (lUp == null || rUp == null || lFoot == null || rFoot == null || lToes == null || rToes == null)
                    return (0f, 0f, 0f, 0f, null);

                float sumL = 0f, sumR = 0f, sumYawL = 0f, sumYawR = 0f;
                int count = 0, cntL = 0, cntR = 0;
                var sb = logFrames ? new StringBuilder() : null;
                float len = Mathf.Max(0.05f, clip.length);
                for (int i = 0; i < samples; i++)
                {
                    float t = len * (i / (float)Mathf.Max(1, samples));
                    playable.SetTime(t);
                    graph.Evaluate(0.001f);

                    Vector3 rightAxis = rUp.position - lUp.position;
                    rightAxis.y = 0f;
                    if (rightAxis.sqrMagnitude < 1e-6f) continue;
                    rightAxis.Normalize();
                    Vector3 bodyFwd = Vector3.Cross(rightAxis, Vector3.up).normalized;

                    Vector3 lf = lToes.position - lFoot.position;
                    Vector3 rf = rToes.position - rFoot.position;
                    float lFlat = new Vector2(lf.x, lf.z).magnitude;
                    float rFlat = new Vector2(rf.x, rf.z).magnitude;
                    float lTot = Mathf.Max(1e-4f, lf.magnitude);
                    float rTot = Mathf.Max(1e-4f, rf.magnitude);
                    float ld = FlatDot(lf, bodyFwd);
                    float rd = FlatDot(rf, bodyFwd);
                    float ly = SignedOutYaw(lf, bodyFwd, -rightAxis);
                    float ry = SignedOutYaw(rf, bodyFwd, rightAxis);
                    sumL += ld;
                    sumR += rd;
                    // Mede yaw apenas quando o pé está majoritariamente horizontal e para frente (não apontado verticalmente para baixo no ar)
                    if (ld > 0.5f && lFlat / lTot > 0.45f) { sumYawL += ly; cntL++; }
                    if (rd > 0.5f && rFlat / rTot > 0.45f) { sumYawR += ry; cntR++; }
                    if (sb != null)
                    {
                        float torsoTw = 0f;
                        if (lSh != null && rSh != null)
                        {
                            Vector3 shR = rSh.position - lSh.position; shR.y = 0f;
                            if (shR.sqrMagnitude > 1e-6f)
                            {
                                Vector3 shFwd = Vector3.Cross(shR.normalized, Vector3.up).normalized;
                                torsoTw = SignedOutYaw(shFwd, bodyFwd, rightAxis);
                            }
                        }
                        sb.Append($"[f{i}:L={ld:F2}/{ly:+0;-0}°,R={rd:F2}/{ry:+0;-0}°,tw={torsoTw:+0;-0}°] ");
                    }
                    count++;
                }
                return count > 0
                    ? (sumL / count, sumR / count, cntL > 0 ? sumYawL / cntL : 0f, cntR > 0 ? sumYawR / cntR : 0f, sb?.ToString())
                    : (0f, 0f, 0f, 0f, null);
            }
            finally
            {
                if (graph.IsValid()) graph.Destroy();
            }
        }

        static float FlatDot(Vector3 v, Vector3 fwd)
        {
            v.y = 0f;
            if (v.sqrMagnitude < 1e-6f) return 0f;
            return Vector3.Dot(v.normalized, fwd);
        }

        static float SignedOutYaw(Vector3 v, Vector3 fwd, Vector3 outDir)
        {
            v.y = 0f;
            if (v.sqrMagnitude < 1e-6f) return 0f;
            v.Normalize();
            return Mathf.Atan2(Vector3.Dot(v, outDir), Vector3.Dot(v, fwd)) * Mathf.Rad2Deg;
        }

        static AnimationClip LoadFirstClip(string fbxPath)
        {
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip c && !c.name.StartsWith("__preview__"))
                    return c;
            }
            return null;
        }

        static void AppendBoneSummary(Animator animator, StringBuilder report)
        {
            foreach (var hb in CoreRequiredBones)
            {
                var t = animator.GetBoneTransform(hb);
                if (t == null) continue;
                var e = t.localRotation.eulerAngles;
                float rx = Mathf.DeltaAngle(0f, e.x);
                float ry = Mathf.DeltaAngle(0f, e.y);
                float rz = Mathf.DeltaAngle(0f, e.z);
                report.AppendLine($"    {HumanTrait.BoneName[(int)hb],-16} -> {t.name,-28} pos=({t.position.x:F3},{t.position.y:F3},{t.position.z:F3}) lrot=({rx:F1},{ry:F1},{rz:F1})");
            }
        }
    }
}