using UnityEngine;

public class StudentSpatialPosture : MonoBehaviour
{
    private Student3D owner;
    private Transform visualRoot;
    private Vector3 baseLocalPos;
    private Quaternion baseLocalRot = Quaternion.identity;
    private Vector3 baseLocalScale = Vector3.one;
    private bool hasBaseTransform = false;
    private float phaseOffset;

    // Spatial state
    private float spatialMood = 0f;
    private bool hasBadZone = false;
    private bool hasBadSynergy = false;
    private bool hasBadNeighbor = false;
    private Vector3 badNeighborWorldPos;

    // Drag pendulum tracking
    private Vector3 prevWorldPos;
    private Vector3 smoothedDragVel;
    private bool wasDragged = false;

    // Smoothed blend state
    private Vector3 currentPosOffset;
    private Vector3 currentEulerOffset;
    private Vector3 currentScaleMult = Vector3.one;

    // One-shot reaction state
    private float reactionTimer = -1f;
    private float reactionDuration = 0.5f;
    private bool reactionIsPositive = true;
    private Vector3 reactionAwayLocalDir = Vector3.zero;

    // Cartoon nag-slap (face flatten + puff + spring-back)
    private Transform headBone;
    private Vector3 baseHeadScale = Vector3.one;
    private bool hasHeadBone = false;
    private float nagSlapTimer = -1f;
    private const float NagSlapDuration = 0.72f;

    public bool HasVisualRoot => visualRoot != null && hasBaseTransform;

    public void Bind(Student3D student, Transform characterModelRoot, Animator anim = null)
    {
        owner = student;
        visualRoot = characterModelRoot;

        if (visualRoot != null && !hasBaseTransform)
        {
            baseLocalPos = visualRoot.localPosition;
            baseLocalRot = visualRoot.localRotation;
            baseLocalScale = visualRoot.localScale;
            hasBaseTransform = true;
            phaseOffset = Random.Range(0f, 100f);
        }

        if (!hasHeadBone && visualRoot != null)
        {
            Transform foundHead = null;
            if (anim != null && anim.isHuman)
            {
                foundHead = anim.GetBoneTransform(HumanBodyBones.Head);
            }
            if (foundHead == null)
            {
                foundHead = FindChildRecursiveIgnoreCase(visualRoot, "head");
            }
            if (foundHead != null)
            {
                headBone = foundHead;
                baseHeadScale = headBone.localScale;
                hasHeadBone = true;
            }
        }
    }

    public void TriggerNagSlap()
    {
        nagSlapTimer = 0f;
    }

    private static Transform FindChildRecursiveIgnoreCase(Transform root, string targetName)
    {
        if (root == null) return null;
        if (string.Equals(root.name, targetName, System.StringComparison.OrdinalIgnoreCase))
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform match = FindChildRecursiveIgnoreCase(root.GetChild(i), targetName);
            if (match != null) return match;
        }
        return null;
    }

    public void SetSpatialState(float moodScore, bool badZone, bool badSynergy, Vector3 avgBadNeighborPos, bool hasBadNeighborFlag)
    {
        spatialMood = moodScore;
        hasBadZone = badZone;
        hasBadSynergy = badSynergy;
        badNeighborWorldPos = avgBadNeighborPos;
        hasBadNeighbor = hasBadNeighborFlag;
    }

    public void TriggerReaction(bool isPositive, Vector3? awayFromWorldPos = null)
    {
        reactionDuration = isPositive ? 0.54f : 0.46f;
        reactionTimer = 0f;
        reactionIsPositive = isPositive;

        if (!isPositive && awayFromWorldPos.HasValue && owner != null)
        {
            Vector3 diff = owner.transform.position - awayFromWorldPos.Value;
            diff.y = 0f;
            if (diff.sqrMagnitude > 0.0001f)
            {
                Vector3 localDir = owner.transform.InverseTransformDirection(diff.normalized);
                localDir.y = 0f;
                reactionAwayLocalDir = localDir.sqrMagnitude > 0.0001f ? localDir.normalized : Vector3.zero;
            }
            else
            {
                reactionAwayLocalDir = Vector3.zero;
            }
        }
        else
        {
            reactionAwayLocalDir = Vector3.zero;
        }
    }

    private void LateUpdate()
    {
        if (!HasVisualRoot || owner == null) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float t = Time.unscaledTime + phaseOffset;

        // 1. Elastic pendulum tilt while dragged
        if (owner.IsDragged)
        {
            if (!wasDragged)
            {
                prevWorldPos = owner.transform.position;
                smoothedDragVel = Vector3.zero;
                reactionTimer = -1f;
                nagSlapTimer = -1f;
                if (hasHeadBone && headBone != null) headBone.localScale = baseHeadScale;
                wasDragged = true;
            }

            Vector3 instantVel = (owner.transform.position - prevWorldPos) / Mathf.Max(dt, 0.001f);
            instantVel.y = 0f;
            prevWorldPos = owner.transform.position;
            smoothedDragVel = Vector3.Lerp(smoothedDragVel, instantVel, 1f - Mathf.Exp(-14f * dt));

            Vector3 localVel = owner.transform.InverseTransformDirection(smoothedDragVel);
            float tiltZ = Mathf.Clamp(localVel.x * 2.4f, -26f, 26f);
            float tiltX = Mathf.Clamp(-localVel.z * 2.4f, -26f, 26f);
            float dangle = Mathf.Sin(t * 11f) * 6f;

            Vector3 dragEuler = new Vector3(tiltX + 8f, dangle, tiltZ + dangle * 0.6f);
            Vector3 dragScale = new Vector3(0.94f, 1.10f, 0.94f);
            Vector3 dragPos = new Vector3(0f, Mathf.Sin(t * 10f) * 0.04f, 0f);

            float dragLerp = 1f - Mathf.Exp(-14f * dt);
            currentPosOffset = Vector3.Lerp(currentPosOffset, dragPos, dragLerp);
            currentEulerOffset = Vector3.Lerp(currentEulerOffset, dragEuler, dragLerp);
            currentScaleMult = Vector3.Lerp(currentScaleMult, dragScale, dragLerp);

            ApplyVisualTransform(Vector3.zero, Vector3.zero, Vector3.one);
            return;
        }

        if (wasDragged)
        {
            wasDragged = false;
            smoothedDragVel = Vector3.zero;
        }

        // 2. State-driven Cartoon Procedural Posture
        Vector3 targetPos = Vector3.zero;
        Vector3 targetEuler = Vector3.zero;
        Vector3 targetScale = Vector3.one;

        bool allowSpatialOverlay = false;
        bool inPrepPhase = Logic.Instance != null && Logic.Instance.currentPhase == PartialPhase.Preparation;

        switch (owner.currentState)
        {
            case StudentState.DroppedOut:
                targetPos = new Vector3(0f, -0.08f, 0f);
                targetEuler = new Vector3(20f, 0f, 0f);
                targetScale = new Vector3(1.10f, 0.84f, 1.10f);
                break;

            case StudentState.Graduated:
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 6f));
                targetPos = new Vector3(0f, hop * 0.26f, 0f);
                targetEuler = new Vector3(-5f * hop, 0f, Mathf.Sin(t * 6f) * 10f);
                targetScale = new Vector3(1f - 0.06f * hop, 1f + 0.12f * hop, 1f - 0.06f * hop);
                break;
            }

            case StudentState.Burnout:
            {
                float shake = Mathf.Sin(t * 44f);
                float shake2 = Mathf.Cos(t * 37f);
                float pant = Mathf.Sin(t * 9f) * 0.06f;
                targetPos = new Vector3(shake * 0.06f, -0.07f, shake2 * 0.04f);
                targetEuler = new Vector3(18f + Mathf.Sin(t * 9f) * 4f, shake * 9f, shake2 * 8f);
                targetScale = new Vector3(1.13f + pant, 0.84f - pant, 1.13f + pant);
                break;
            }

            case StudentState.Flow:
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 7.5f));
                targetPos = new Vector3(0f, hop * 0.14f, 0f);
                targetEuler = new Vector3(-6f + Mathf.Sin(t * 7.5f) * 4f, Mathf.Sin(t * 3.75f) * 6f, Mathf.Sin(t * 7.5f) * 7f);
                targetScale = new Vector3(1.04f - 0.10f * hop, 0.94f + 0.16f * hop, 1.04f - 0.10f * hop);
                allowSpatialOverlay = true;
                break;
            }

            case StudentState.Distracted:
            {
                float look = Mathf.Sin(t * 3.1f);
                targetPos = new Vector3(0f, Mathf.Abs(look) * 0.05f, 0f);
                targetEuler = new Vector3(-10f + Mathf.Sin(t * 6.2f) * 3f, look * 28f, look * 10f);
                targetScale = new Vector3(1.03f, 0.97f, 1.03f);
                break;
            }

            case StudentState.Resting:
                ComputeRestPosture(t, true, out targetPos, out targetEuler, out targetScale);
                allowSpatialOverlay = inPrepPhase;
                break;

            case StudentState.Finished:
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 5f));
                targetPos = new Vector3(0f, hop * 0.10f, 0f);
                targetEuler = new Vector3(-7f, 0f, Mathf.Sin(t * 5f) * 7f);
                targetScale = new Vector3(1f - 0.04f * hop, 1f + 0.08f * hop, 1f - 0.04f * hop);
                allowSpatialOverlay = true;
                break;
            }

            case StudentState.Working:
            default:
                if (inPrepPhase)
                {
                    ComputeRestPosture(t, false, out targetPos, out targetEuler, out targetScale);
                }
                else
                {
                    ComputeWorkingPersonalityPosture(t, out targetPos, out targetEuler, out targetScale);
                }
                allowSpatialOverlay = true;
                break;
        }

        // 3. Active 50% Doubt attention-grabbing overlay
        if (owner.hasActiveQuestion &&
            (owner.currentState == StudentState.Working || owner.currentState == StudentState.Flow))
        {
            float qWave = Mathf.Sin(t * 6.5f);
            float qHop = Mathf.Abs(qWave);
            targetPos.y += qHop * 0.14f;
            targetEuler.z += qWave * 11f;
            targetScale = Vector3.Scale(targetScale, new Vector3(0.96f, 1.08f, 0.96f));
        }

        // 4. Spatial Mood overlay (bad position / bad synergy / good synergy)
        if (allowSpatialOverlay)
        {
            if (hasBadZone || hasBadSynergy || spatialMood < -0.10f)
            {
                float severity = Mathf.Clamp(Mathf.Max(-spatialMood, 0.35f) / 0.7f, 0.55f, 1.0f);

                // Discomfort hunch / squash
                targetScale = Vector3.Scale(targetScale, new Vector3(
                    1f + 0.06f * severity,
                    1f - 0.09f * severity,
                    1f + 0.06f * severity));

                // Periodic exasperated shudder / fidget burst
                float cycle = Mathf.Repeat(t, 1.75f);
                float shudder = 0f;
                if (cycle < 0.28f)
                {
                    float st = cycle / 0.28f;
                    shudder = Mathf.Sin(st * Mathf.PI * 5f) * Mathf.Sin(st * Mathf.PI) * severity;
                }

                if (hasBadNeighbor)
                {
                    Vector3 diff = owner.transform.position - badNeighborWorldPos;
                    diff.y = 0f;
                    Vector3 awayLocal = Vector3.zero;
                    if (diff.sqrMagnitude > 0.0001f)
                    {
                        awayLocal = owner.transform.InverseTransformDirection(diff.normalized);
                        awayLocal.y = 0f;
                        if (awayLocal.sqrMagnitude > 0.0001f) awayLocal.Normalize();
                    }

                    targetEuler.z += -awayLocal.x * 15f * severity + shudder * 9f;
                    targetEuler.x += awayLocal.z * 12f * severity + 6f * severity;
                    targetEuler.y += Mathf.Sin(t * 2.6f) * 8f * severity + shudder * 10f;
                    targetPos += new Vector3(
                        awayLocal.x * 0.16f * severity + shudder * 0.05f,
                        -0.04f * severity,
                        awayLocal.z * 0.16f * severity);
                }
                else
                {
                    targetEuler.x += (10f + Mathf.Sin(t * 2.2f) * 3f) * severity;
                    targetEuler.z += Mathf.Sin(t * 3.2f) * 8f * severity + shudder * 10f;
                    targetEuler.y += Mathf.Sin(t * 1.9f) * 14f * severity;
                    targetPos += new Vector3(
                        shudder * 0.05f,
                        -0.05f * severity + Mathf.Sin(t * 4.4f) * 0.02f,
                        0f);
                }
            }
            else if (spatialMood > 0.12f)
            {
                float joy = Mathf.Clamp01(spatialMood / 0.7f);
                float bob = Mathf.Abs(Mathf.Sin(t * 4.2f));
                targetPos.y += bob * 0.06f * joy;
                targetEuler.x += -3f * joy;
                targetEuler.z += Mathf.Sin(t * 4.2f) * 4.5f * joy;
                targetScale = Vector3.Scale(targetScale, new Vector3(
                    1f - 0.03f * bob * joy,
                    1f + 0.05f * bob * joy,
                    1f - 0.03f * bob * joy));
            }
        }

        float lerpFactor = 1f - Mathf.Exp(-8f * dt);
        currentPosOffset = Vector3.Lerp(currentPosOffset, targetPos, lerpFactor);
        currentEulerOffset = Vector3.Lerp(currentEulerOffset, targetEuler, lerpFactor);
        currentScaleMult = Vector3.Lerp(currentScaleMult, targetScale, lerpFactor);

        // 5. One-shot reactions layered on top
        Vector3 reactPos = Vector3.zero;
        Vector3 reactEuler = Vector3.zero;
        Vector3 reactScale = Vector3.one;

        if (reactionTimer >= 0f)
        {
            reactionTimer += dt;
            if (reactionTimer >= reactionDuration)
            {
                reactionTimer = -1f;
            }
            else
            {
                float rt = Mathf.Clamp01(reactionTimer / reactionDuration);
                if (reactionIsPositive)
                {
                    float hop = Mathf.Sin(rt * Mathf.PI);
                    reactPos = new Vector3(0f, hop * 0.44f, 0f);

                    float sxz = 1f;
                    float sy = 1f;
                    if (rt < 0.22f)
                    {
                        float u = rt / 0.22f;
                        float s = Mathf.Sin(u * Mathf.PI * 0.5f);
                        sxz = Mathf.Lerp(1f, 1.16f, s);
                        sy = Mathf.Lerp(1f, 0.82f, s);
                    }
                    else if (rt < 0.72f)
                    {
                        float u = (rt - 0.22f) / 0.50f;
                        float s = Mathf.Sin(u * Mathf.PI);
                        sxz = Mathf.Lerp(1f, 0.88f, s);
                        sy = Mathf.Lerp(1f, 1.22f, s);
                    }
                    else
                    {
                        float u = (rt - 0.72f) / 0.28f;
                        float land = Mathf.Sin(u * Mathf.PI);
                        sxz = Mathf.Lerp(1f, 1.15f, land * (1f - u * 0.35f));
                        sy = Mathf.Lerp(1f, 0.84f, land * (1f - u * 0.35f));
                    }

                    reactScale = new Vector3(sxz, sy, sxz);
                    reactEuler = new Vector3(
                        -6f * hop,
                        Mathf.Sin(rt * Mathf.PI * 2f) * 10f,
                        Mathf.Sin(rt * Mathf.PI * 3f) * 12f * (1f - rt * 0.3f));
                }
                else
                {
                    float decay = 1f - rt;
                    float rattle = Mathf.Sin(rt * Mathf.PI * 7f) * decay;
                    float squashAmt = Mathf.Sin(Mathf.Clamp01(rt / 0.55f) * Mathf.PI);

                    reactScale = new Vector3(
                        1f + 0.20f * squashAmt,
                        1f - 0.22f * squashAmt,
                        1f + 0.20f * squashAmt);
                    reactEuler = new Vector3(
                        12f * decay,
                        rattle * 15f,
                        rattle * 16f - reactionAwayLocalDir.x * 14f * decay);
                    reactPos = new Vector3(
                        reactionAwayLocalDir.x * 0.22f * decay + rattle * 0.06f,
                        -0.06f * squashAmt,
                        reactionAwayLocalDir.z * 0.22f * decay);
                }
            }
        }

        // 6. Cartoon Nag-Slap overlay (face flatten + puff + elastic spring-back)
        if (nagSlapTimer >= 0f)
        {
            nagSlapTimer += dt;
            if (nagSlapTimer >= NagSlapDuration)
            {
                nagSlapTimer = -1f;
                if (hasHeadBone && headBone != null) headBone.localScale = baseHeadScale;
            }
            else
            {
                float faceDepthScale;
                float faceWideScale;
                Vector3 slapPos;
                Vector3 slapEuler;
                Vector3 slapBodyScale;

                if (nagSlapTimer < 0.08f)
                {
                    // Phase 1: Instant POW! slam
                    float u = nagSlapTimer / 0.08f;
                    float ease = 1f - (1f - u) * (1f - u);
                    faceDepthScale = Mathf.Lerp(1f, 0.22f, ease);
                    faceWideScale = Mathf.Lerp(1f, 1.50f, ease);
                    slapPos = new Vector3(0f, -0.04f * ease, -0.18f * ease);
                    slapEuler = new Vector3(-18f * ease, 0f, 12f * ease);
                    slapBodyScale = new Vector3(1f + 0.12f * ease, 1f - 0.14f * ease, 1f + 0.12f * ease);
                }
                else if (nagSlapTimer < 0.26f)
                {
                    // Phase 2: Cartoon pancake hold + dizzy rattle
                    float u = (nagSlapTimer - 0.08f) / 0.18f;
                    float rattle = Mathf.Sin(u * Mathf.PI * 5f);
                    faceDepthScale = 0.24f + 0.04f * Mathf.Abs(rattle);
                    faceWideScale = 1.48f - 0.04f * u;
                    slapPos = new Vector3(rattle * 0.05f, -0.04f * (1f - u), -0.16f * (1f - u * 0.4f));
                    slapEuler = new Vector3(-18f * (1f - u * 0.3f), rattle * 9f, 12f * (1f - u) + rattle * 10f);
                    float bs = Mathf.Lerp(0.10f, 0.02f, u);
                    slapBodyScale = new Vector3(1f + bs, 1f - bs, 1f + bs);
                }
                else
                {
                    // Phase 3: BOING! elastic damped spring-back
                    float u = (nagSlapTimer - 0.26f) / 0.46f;
                    float spring = Mathf.Cos(u * Mathf.PI * 2.5f) * Mathf.Exp(-4.2f * u);
                    faceDepthScale = Mathf.Clamp(1f - 0.76f * spring, 0.20f, 1.35f);
                    faceWideScale = Mathf.Clamp(1f + 0.46f * spring, 0.80f, 1.55f);
                    slapPos = new Vector3(0f, 0f, -0.10f * spring);
                    slapEuler = new Vector3(-12f * spring, Mathf.Sin(u * Mathf.PI * 3f) * 6f * (1f - u), 0f);
                    slapBodyScale = Vector3.one;
                }

                reactPos += slapPos;
                reactEuler += slapEuler;

                if (hasHeadBone && headBone != null)
                {
                    Vector3 faceLocal = headBone.InverseTransformDirection(owner.transform.forward);
                    float ax = Mathf.Abs(faceLocal.x);
                    float ay = Mathf.Abs(faceLocal.y);
                    float az = Mathf.Abs(faceLocal.z);

                    Vector3 headMult;
                    if (ax >= ay && ax >= az)
                        headMult = new Vector3(faceDepthScale, faceWideScale, faceWideScale);
                    else if (ay >= ax && ay >= az)
                        headMult = new Vector3(faceWideScale, faceDepthScale, faceWideScale);
                    else
                        headMult = new Vector3(faceWideScale, faceWideScale, faceDepthScale);

                    headBone.localScale = Vector3.Scale(baseHeadScale, headMult);
                }
                else
                {
                    slapBodyScale = Vector3.Scale(slapBodyScale, new Vector3(faceWideScale, faceWideScale * 0.92f, faceDepthScale));
                }

                reactScale = Vector3.Scale(reactScale, slapBodyScale);
            }
        }

        ApplyVisualTransform(reactPos, reactEuler, reactScale);
    }

    private void ComputeRestPosture(float t, bool isDeepRest, out Vector3 pos, out Vector3 euler, out Vector3 scale)
    {
        float breath = Mathf.Sin(t * (isDeepRest ? 2.2f : 1.8f));
        pos = new Vector3(0f, (isDeepRest ? -0.04f : -0.01f) + breath * 0.02f, 0f);
        euler = new Vector3(
            (isDeepRest ? 12f : 5f) + breath * (isDeepRest ? 7f : 4f),
            0f,
            Mathf.Sin(t * 1.4f) * (isDeepRest ? 6f : 3f));
        float bAmt = isDeepRest ? 0.055f : 0.03f;
        scale = new Vector3(1f + bAmt * breath, 1f - bAmt * breath, 1f + bAmt * breath);
    }

    private void ComputeWorkingPersonalityPosture(float t, out Vector3 pos, out Vector3 euler, out Vector3 scale)
    {
        StudentPersonality type = owner.personalityData != null
            ? owner.personalityData.personalityType
            : StudentPersonality.Normal;

        float study = Mathf.Abs(Mathf.Sin(t * 5.2f));
        pos = new Vector3(0f, study * 0.03f, 0f);
        euler = Vector3.zero;
        scale = new Vector3(1f - 0.02f * study, 1f + 0.03f * study, 1f - 0.02f * study);

        switch (type)
        {
            case StudentPersonality.Nerd:
                pos.y = study * 0.045f;
                euler = new Vector3(6f + Mathf.Sin(t * 5.2f) * 2.5f, 0f, 0f);
                scale = new Vector3(1f - 0.03f * study, 1f + 0.045f * study, 1f - 0.03f * study);
                break;

            case StudentPersonality.Slacker:
                pos.y = Mathf.Sin(t * 2.4f) * 0.02f;
                euler = new Vector3(-7f, Mathf.Sin(t * 2.0f) * 4f, Mathf.Sin(t * 2.2f) * 5f);
                scale = new Vector3(1.03f, 0.97f, 1.03f);
                break;

            case StudentPersonality.Anxious:
                pos.y = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.03f;
                euler = new Vector3(3f, Mathf.Sin(t * 8.5f) * 3f, Mathf.Sin(t * 9f) * 4f);
                scale = new Vector3(1.02f, 0.98f, 1.02f);
                break;

            case StudentPersonality.Bully:
                euler = new Vector3(-2f, Mathf.Sin(t * 3.4f) * 6f, Mathf.Sin(t * 3.4f) * 7f);
                scale = new Vector3(1.04f, 0.98f, 1.04f);
                break;

            case StudentPersonality.Cool:
                euler = new Vector3(-4f + Mathf.Sin(t * 4.5f) * 4f, Mathf.Sin(t * 2.3f) * 4f, Mathf.Sin(t * 2.3f) * 3f);
                break;

            default:
                euler = new Vector3(Mathf.Sin(t * 5.2f) * 2f, 0f, Mathf.Sin(t * 2.6f) * 2f);
                break;
        }
    }

    private void ApplyVisualTransform(Vector3 reactPos, Vector3 reactEuler, Vector3 reactScale)
    {
        visualRoot.localPosition = baseLocalPos + currentPosOffset + reactPos;
        visualRoot.localRotation = baseLocalRot * Quaternion.Euler(currentEulerOffset + reactEuler);
        visualRoot.localScale = Vector3.Scale(baseLocalScale, Vector3.Scale(currentScaleMult, reactScale));
    }
}
