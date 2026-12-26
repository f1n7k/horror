using UnityEngine;

namespace Yohaku
{
    /// <summary>
    /// Local polar weather. The dome is rendered from its inside; the existing Claude
    /// terrain remains the only walkable ground. Snow particles are slow and world-space.
    /// </summary>
    public sealed class YohakuPolarWeather : MonoBehaviour
    {
        [SerializeField] private Transform followTarget;
        [SerializeField] private float domeRadius = 88f;
        [SerializeField] private float snowArea = 46f;
        [SerializeField] private float snowHeight = 17f;
        [SerializeField] private float snowfallRate = 780f;

        private Transform dome;
        private Renderer domeRenderer;
        private ParticleSystem snowfall;
        private ParticleSystemRenderer snowfallRenderer;
        private Material domeMaterial;
        private Material snowMaterial;
        private bool indoors;

        public void Configure(Transform target)
        {
            followTarget = target;
        }

        private void Awake()
        {
            if (followTarget == null)
            {
                var player = GameObject.FindWithTag("Player");
                if (player != null) followTarget = player.transform;
            }

            CreateDarkDome();
            CreateSnowfall();
            ApplyEnvironment(false);
        }

        private void LateUpdate()
        {
            if (followTarget == null) return;

            Vector3 position = followTarget.position;
            if (dome != null) dome.position = position;
            if (snowfall != null)
                snowfall.transform.position = position + Vector3.up * (snowHeight * .5f);
        }

        public void SetIndoors(bool value)
        {
            if (indoors == value) return;
            indoors = value;
            ApplyEnvironment(value);
        }

        private void ApplyEnvironment(bool interior)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = interior
                ? new Color(.035f, .050f, .070f)
                : new Color(.006f, .012f, .024f);
            // Short exterior visibility hides the edge of the generated terrain without
            // placing a second floating plane over the walkable station ground.
            RenderSettings.fogDensity = interior ? .0065f : .038f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = interior
                ? new Color(.12f, .15f, .19f)
                : new Color(.055f, .075f, .105f);

            if (domeRenderer != null) domeRenderer.enabled = !interior;
            if (snowfall != null)
            {
                var emission = snowfall.emission;
                emission.rateOverTime = interior ? 0f : snowfallRate;
            }

            foreach (Camera camera in Camera.allCameras)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = interior
                    ? new Color(.015f, .022f, .035f)
                    : new Color(.002f, .004f, .012f);
            }
        }

        private void CreateDarkDome()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Polar_Night_Dome";
            go.transform.localScale = Vector3.one * domeRadius * 2f;
            go.transform.position = followTarget != null ? followTarget.position : Vector3.zero;

            Collider collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);

            Shader shader = Shader.Find("YOHaku/PolarNightDome");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");

            domeMaterial = new Material(shader);
            if (domeMaterial.HasProperty("_ZenithColor"))
                domeMaterial.SetColor("_ZenithColor", new Color(.0015f, .003f, .009f, 1f));
            if (domeMaterial.HasProperty("_HorizonColor"))
                domeMaterial.SetColor("_HorizonColor", new Color(.009f, .019f, .034f, 1f));
            if (domeMaterial.HasProperty("_StarStrength"))
                domeMaterial.SetFloat("_StarStrength", .22f);
            if (domeMaterial.HasProperty("_BaseColor"))
                domeMaterial.SetColor("_BaseColor", new Color(.003f, .006f, .014f, 1f));
            if (domeMaterial.HasProperty("_Color"))
                domeMaterial.SetColor("_Color", new Color(.003f, .006f, .014f, 1f));
            // URP Unlit exposes _Cull; the custom shader uses Cull Front.
            if (domeMaterial.HasProperty("_Cull"))
                domeMaterial.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Front);

            domeRenderer = go.GetComponent<Renderer>();
            domeRenderer.sharedMaterial = domeMaterial;
            domeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            domeRenderer.receiveShadows = false;
            dome = go.transform;
        }

        private void CreateSnowfall()
        {
            var go = new GameObject("Polar_Snowfall");
            go.transform.position = followTarget != null
                ? followTarget.position + Vector3.up * (snowHeight * .5f)
                : Vector3.up * (snowHeight * .5f);

            snowfall = go.AddComponent<ParticleSystem>();
            var main = snowfall.main;
            main.loop = true;
            main.duration = 12f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(18f, 26f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.04f, .18f);
            main.startSize = new ParticleSystem.MinMaxCurve(.025f, .078f);
            main.startColor = new Color(.86f, .93f, 1f, .84f);
            main.maxParticles = 14000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = .015f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.stopAction = ParticleSystemStopAction.None;

            var emission = snowfall.emission;
            emission.rateOverTime = snowfallRate;

            var shape = snowfall.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(snowArea, 1f, snowArea);

            var velocity = snowfall.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            // A steady lateral polar wind with a slow, drifting fall.
            velocity.x = new ParticleSystem.MinMaxCurve(-1.05f, -.48f);
            velocity.y = new ParticleSystem.MinMaxCurve(-.92f, -.48f);
            velocity.z = new ParticleSystem.MinMaxCurve(-.18f, .32f);

            var noise = snowfall.noise;
            noise.enabled = true;
            noise.strength = .12f;
            noise.frequency = .12f;
            noise.scrollSpeed = .07f;
            noise.damping = true;

            snowfallRenderer = go.GetComponent<ParticleSystemRenderer>();
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit");
            snowMaterial = new Material(particleShader);
            if (snowMaterial.HasProperty("_BaseColor"))
                snowMaterial.SetColor("_BaseColor", new Color(.88f, .95f, 1f, .88f));
            if (snowMaterial.HasProperty("_Color"))
                snowMaterial.SetColor("_Color", new Color(.88f, .95f, 1f, .88f));
            snowfallRenderer.sharedMaterial = snowMaterial;
            snowfallRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            snowfallRenderer.sortMode = ParticleSystemSortMode.Distance;
            snowfallRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            snowfallRenderer.receiveShadows = false;

            snowfall.Play(true);
        }

        private void OnDestroy()
        {
            if (snowfall != null)
                snowfall.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (domeMaterial != null) Destroy(domeMaterial);
            if (snowMaterial != null) Destroy(snowMaterial);
        }
    }
}