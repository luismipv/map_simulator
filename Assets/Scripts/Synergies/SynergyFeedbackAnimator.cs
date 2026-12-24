using UnityEngine;
using UnityEngine.Rendering;

public class SynergyFeedbackAnimator : MonoBehaviour
{
    private static Material positiveMeshMat;
    private static Material negativeMeshMat;

    private bool initialized = false;
    private bool isPositive = true;
    private float elapsed = 0f;
    private float duration = 2.15f;

    private Vector3 baseLocalPos;
    private Quaternion baseLocalRot = Quaternion.identity;
    private Vector3 baseLocalScale = Vector3.one;

    public void Initialize(bool positive, float lifetime = 2.15f)
    {
        baseLocalPos = transform.localPosition;
        baseLocalRot = transform.localRotation;
        baseLocalScale = transform.localScale;

        isPositive = positive;
        duration = Mathf.Max(0.4f, lifetime);
        elapsed = 0f;
        initialized = true;

        ApplyCartoonColorsAndMaterials();
        Destroy(gameObject, duration + 0.05f);
    }

    private static Material GetOrCreateCartoonMeshMaterial(bool positive)
    {
        if (positive && positiveMeshMat != null) return positiveMeshMat;
        if (!positive && negativeMeshMat != null) return negativeMeshMat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        mat.name = positive ? "SynergyHeart_CartoonMat" : "SynergyNegative_CartoonMat";

        Color baseColor = positive
            ? new Color(1f, 0.28f, 0.56f, 1f)
            : new Color(1f, 0.22f, 0.16f, 1f);
        Color emissionColor = positive
            ? new Color(0.95f, 0.22f, 0.50f, 1f)
            : new Color(0.90f, 0.15f, 0.10f, 1f);
        float smoothness = positive ? 0.72f : 0.55f;

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor);
        }

        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);

        if (positive) positiveMeshMat = mat;
        else negativeMeshMat = mat;

        return mat;
    }

    private void ApplyCartoonColorsAndMaterials()
    {
        ParticleSystem[] systems = GetComponentsInChildren<ParticleSystem>(true);
        Material iconMat = GetOrCreateCartoonMeshMaterial(isPositive);

        foreach (ParticleSystem ps in systems)
        {
            if (ps == null) continue;

            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            string n = ps.gameObject.name;

            bool isSolidIconMesh =
                (psr != null && psr.sharedMaterial != null &&
                 psr.sharedMaterial.name.IndexOf("ToonShader", System.StringComparison.OrdinalIgnoreCase) >= 0) ||
                n.IndexOf("Heart", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Question", System.StringComparison.OrdinalIgnoreCase) >= 0;

            var main = ps.main;

            if (isSolidIconMesh)
            {
                if (psr != null)
                {
                    psr.sharedMaterial = iconMat;
                    psr.shadowCastingMode = ShadowCastingMode.Off;
                    psr.receiveShadows = false;
                }

                main.startColor = Color.white;
                main.simulationSpeed = isPositive ? 1.25f : 1.35f;
                continue;
            }

            // Auxiliary particle systems: brighten colors without swapping their soft/additive materials
            if (n.IndexOf("Sparkle", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                main.startColor = isPositive
                    ? new Color(1f, 0.90f, 0.36f, 1f)
                    : new Color(1f, 0.64f, 0.18f, 1f);
            }
            else if (n.IndexOf("Glow", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                main.startColor = isPositive
                    ? new Color(1f, 0.55f, 0.82f, 0.85f)
                    : new Color(1f, 0.30f, 0.22f, 0.85f);
            }
            else if (n.IndexOf("Beam", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                main.startColor = isPositive
                    ? new Color(1f, 0.68f, 0.88f, 0.85f)
                    : new Color(1f, 0.30f, 0.22f, 0.85f);
            }
        }
    }

    private void Update()
    {
        if (!initialized) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        elapsed += dt;
        float t = Mathf.Clamp01(elapsed / duration);

        float xOffset = 0f;
        float yOffset = 0f;
        float sx = 1f;
        float sy = 1f;
        float sz = 1f;
        float rotY = 0f;
        float rotZ = 0f;

        if (isPositive)
        {
            if (t < 0.18f)
            {
                float pt = t / 0.18f;
                float scale;
                if (pt < 0.62f)
                {
                    float u = pt / 0.62f;
                    scale = Mathf.Lerp(0.05f, 1.42f, 1f - (1f - u) * (1f - u));
                }
                else
                {
                    float u = (pt - 0.62f) / 0.38f;
                    scale = Mathf.Lerp(1.42f, 1.08f, u);
                }

                float stretchWave = Mathf.Sin(pt * Mathf.PI);
                sx = scale * Mathf.Lerp(1f, 0.92f, stretchWave);
                sy = scale * Mathf.Lerp(1f, 1.14f, stretchWave);
                sz = scale * Mathf.Lerp(1f, 0.92f, stretchWave);

                yOffset = Mathf.Lerp(0f, 0.18f, pt);
                rotZ = Mathf.Sin(pt * Mathf.PI * 2f) * 8f;
            }
            else if (t < 0.82f)
            {
                yOffset = Mathf.SmoothStep(0f, 0.85f, t) + Mathf.Abs(Mathf.Sin(elapsed * 5.2f)) * 0.14f;
                xOffset = Mathf.Sin(elapsed * 6.5f) * 0.16f;

                float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(elapsed * 6.2f)), 3f);
                float pulse = 1.05f + beat * 0.22f;
                sx = pulse;
                sy = pulse + beat * 0.08f;
                sz = pulse;

                rotZ = Mathf.Sin(elapsed * 6.5f) * 14f;
                rotY = Mathf.Sin(elapsed * 4.2f) * 18f;
            }
            else
            {
                float ot = (t - 0.82f) / 0.18f;
                float scale;
                if (ot < 0.2f)
                {
                    scale = Mathf.Lerp(1.08f, 1.22f, ot / 0.2f);
                }
                else
                {
                    float u = (ot - 0.2f) / 0.8f;
                    scale = Mathf.Lerp(1.22f, 0f, u * u);
                }

                yOffset = Mathf.SmoothStep(0f, 0.85f, t) + 0.12f * ot;
                xOffset = Mathf.Sin(elapsed * 6.5f) * 0.16f * (1f - ot);
                sx = scale;
                sy = scale;
                sz = scale;
                rotZ = Mathf.Sin(elapsed * 6.5f) * 14f * (1f - ot);
                rotY = Mathf.Sin(elapsed * 4.2f) * 18f * (1f - ot);
            }
        }
        else
        {
            if (t < 0.14f)
            {
                float pt = t / 0.14f;
                float scale = pt < 0.6f
                    ? Mathf.Lerp(0.1f, 1.32f, pt / 0.6f)
                    : Mathf.Lerp(1.32f, 1.0f, (pt - 0.6f) / 0.4f);

                sx = scale;
                sy = scale;
                sz = scale;
                xOffset = Mathf.Sin(elapsed * 40f) * 0.10f;
                rotZ = Mathf.Sin(elapsed * 34f) * 10f;
            }
            else if (t < 0.82f)
            {
                xOffset = Mathf.Sin(elapsed * 40f) * 0.16f * (1f - t * 0.35f);
                yOffset = t * 0.35f;
                rotZ = Mathf.Sin(elapsed * 34f) * 16f * (1f - t * 0.3f);

                float squash = 0.10f * Mathf.Abs(Mathf.Sin(elapsed * 18f));
                sx = 1f + squash;
                sy = 1f - squash;
                sz = 1f + squash;
            }
            else
            {
                float ot = (t - 0.82f) / 0.18f;
                float scale = Mathf.Lerp(1f, 0f, ot * ot);
                xOffset = Mathf.Sin(elapsed * 40f) * 0.10f * (1f - ot);
                yOffset = t * 0.35f;
                rotZ = Mathf.Sin(elapsed * 34f) * 12f * (1f - ot);
                sx = scale;
                sy = scale;
                sz = scale;
            }
        }

        transform.localPosition = baseLocalPos + new Vector3(xOffset, yOffset, 0f);
        transform.localRotation = baseLocalRot * Quaternion.Euler(0f, rotY, rotZ);
        transform.localScale = Vector3.Scale(baseLocalScale, new Vector3(sx, sy, sz));
    }
}
