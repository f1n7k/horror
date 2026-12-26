using UnityEngine;

namespace Yohaku
{
    /// <summary>
    /// Endless-looking polar exterior: dark enclosing sky, distant fog and local snowfall.
    /// The emitter follows the player while particles remain in world space.
    /// </summary>
    public sealed class YohakuPolarWeather : MonoBehaviour
    {
        [SerializeField] private Transform followTarget;
        [SerializeField] private float domeRadius = 420f;
        [SerializeField] private float snowArea = 42f;
        [SerializeField] private float snowHeight = 22f;

        private Transform dome;
        private ParticleSystem snowfall;
        private Material domeMaterial;
        private Material snowMaterial;

        public void Configure(Transform target) { followTarget = target; }

        private void Awake()
        {
            if (followTarget == null)
            {
                var player = GameObject.FindWithTag("Player");
                if (player != null) followTarget = player.transform;
            }
            CreateDarkDome();
            CreateSnowfall();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.018f, .035f, .055f);
            RenderSettings.fogDensity = .0038f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.10f, .14f, .19f);
        }

        private void LateUpdate()
        {
            if (followTarget == null) return;
            Vector3 position = followTarget.position;
            if (dome != null) dome.position = position;
            if (snowfall != null)
            {
                Vector3 emitter = position + Vector3.up * (snowHeight * .45f);
                snowfall.transform.position = emitter;
            }
        }

        private void CreateDarkDome()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Polar_Night_Dome";
            go.transform.localScale = Vector3.one * domeRadius * 2f;
            go.transform.position = followTarget != null ? followTarget.position : Vector3.zero;
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            domeMaterial = new Material(shader);
            if (domeMaterial.HasProperty("_BaseColor"))
                domeMaterial.SetColor("_BaseColor", new Color(.003f, .008f, .018f, 1f));
            if (domeMaterial.HasProperty("_Color"))
                domeMaterial.SetColor("_Color", new Color(.003f, .008f, .018f, 1f));
            // Render both sides so the camera sees the inside of the sphere.
            if (domeMaterial.HasProperty("_Cull")) domeMaterial.SetFloat("_Cull", 0f);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = domeMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            dome = go.transform;
        }

        private void CreateSnowfall()
        {
            var go = new GameObject("Polar_Snowfall");
            go.transform.position = followTarget != null ? followTarget.position : Vector3.zero;
            snowfall = go.AddComponent<ParticleSystem>();

            var main = snowfall.main;
            main.loop = true;
            main.duration = 8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(.018f, .055f);
            main.startColor = new Color(.78f, .88f, 1f, .78f);
            main.maxParticles = 3600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = .12f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            var emission = snowfall.emission;
            emission.rateOverTime = 300f;

            var shape = snowfall.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(snowArea, 1f, snowArea);

            var velocity = snowfall.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            velocity.y = new ParticleSystem.MinMaxCurve(-3.5f, -2.2f);
            velocity.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);

            var noise = snowfall.noise;
            noise.enabled = true;
            noise.strength = .32f;
            noise.frequency = .22f;
            noise.scrollSpeed = .18f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit");
            snowMaterial = new Material(particleShader);
            if (snowMaterial.HasProperty("_BaseColor")) snowMaterial.SetColor("_BaseColor", new Color(.8f, .9f, 1f, .8f));
            if (snowMaterial.HasProperty("_Color")) snowMaterial.SetColor("_Color", new Color(.8f, .9f, 1f, .8f));
            renderer.sharedMaterial = snowMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            snowfall.Play(true);
        }

        private void OnDestroy()
        {
            if (domeMaterial != null) Destroy(domeMaterial);
            if (snowMaterial != null) Destroy(snowMaterial);
        }
    }
}
