using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Owns Wednesday's office appearance; never advances the week clock.</summary>
    [DisallowMultipleComponent]
    public sealed class PostOfficeWeekEnvironment : MonoBehaviour
    {
        public SpriteRenderer windowBackground;
        public Texture2D rainyTexture;
        [Min(.01f)] public float rainySourceAspect = 16f / 9f;
        public Light daylight;
        public GameObject[] sunlightVolumes = System.Array.Empty<GameObject>();
        [Range(0f, 1f)] public float rainySunMultiplier = .32f;
        public Color rainySunTint = new Color(.73f, .82f, 1f);
        public Color rainyAmbientTint = new Color(.68f, .79f, .96f);
        [Range(0f, 1f)] public float rainyAmbientMultiplier = .8f;
        [Range(0f, 1f)] public float rainyShadowMultiplier = .45f;

        private Sprite originalSprite, rainSprite;
        private SpriteRenderer rainBackground;
        private bool backgroundEnabled;
        private Color sunColor, ambientSky, ambientEquator, ambientGround;
        private float sunIntensity, shadowStrength, ambientIntensity;
        private bool[] volumeStates;
        private bool ownsEnvironment;
        private int currentDay = -1;
        public bool IsRainy => ownsEnvironment && currentDay == 2;
        public bool OwnsEnvironment => ownsEnvironment;
        public SpriteRenderer ActiveBackground => IsRainy ? rainBackground : windowBackground;

        public void BeginWeek()
        {
            ResetPresentation();
            if (!isActiveAndEnabled) return;
            if (windowBackground == null || windowBackground.sprite == null || rainyTexture == null || daylight == null)
            {
                Debug.LogError("S04 weather needs the existing background, rain texture and daylight.", this);
                return;
            }
            originalSprite = windowBackground.sprite;
            backgroundEnabled = windowBackground.enabled;
            sunColor = daylight.color; sunIntensity = daylight.intensity; shadowStrength = daylight.shadowStrength;
            ambientSky = RenderSettings.ambientSkyColor;
            ambientEquator = RenderSettings.ambientEquatorColor;
            ambientGround = RenderSettings.ambientGroundColor;
            ambientIntensity = RenderSettings.ambientIntensity;
            volumeStates = new bool[sunlightVolumes.Length];
            for (int i = 0; i < sunlightVolumes.Length; i++)
                volumeStates[i] = sunlightVolumes[i] != null && sunlightVolumes[i].activeSelf;
            rainSprite = CreateRainSprite();
            rainBackground = Instantiate(windowBackground, windowBackground.transform);
            rainBackground.name = "S04 Rain Background (Runtime)";
            rainBackground.gameObject.hideFlags = HideFlags.DontSave;
            rainBackground.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            rainBackground.sprite = rainSprite;
            rainBackground.drawMode = SpriteDrawMode.Simple;
            // A separate temporary visual keeps the artist's original Transform untouched.
            var footprint = originalSprite.rect.size / originalSprite.pixelsPerUnit;
            var size = rainSprite.bounds.size;
            rainBackground.transform.localScale = new Vector3(footprint.x / size.x, footprint.y / size.y, 1f);
            rainBackground.gameObject.SetActive(false);
            ownsEnvironment = true;
            ApplyDay(0);
        }

        // Keep the authored world footprint and pivot; crop rather than stretch the rain art.
        private Sprite CreateRainSprite()
        {
            float aspect = originalSprite.rect.width / originalSprite.rect.height;
            float width = rainyTexture.width, height = rainyTexture.height;
            // The delivered texture uses NPOT ToNearest. Work in source-image aspect,
            // then size the temporary visual to undo GPU import rescaling without editing art.
            if (rainySourceAspect > aspect) width *= aspect / rainySourceAspect;
            else height *= rainySourceAspect / aspect;
            var rect = new Rect((rainyTexture.width - width) * .5f, (rainyTexture.height - height) * .5f, width, height);
            var pivot = new Vector2(originalSprite.pivot.x / originalSprite.rect.width,
                originalSprite.pivot.y / originalSprite.rect.height);
            float pixelsPerUnit = width / (originalSprite.rect.width / originalSprite.pixelsPerUnit);
            var sprite = Sprite.Create(rainyTexture, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = "S04 Rainy Background (Runtime)";
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        /// <summary>Called only after the day cover is opaque, including long-frame previews.</summary>
        public void ApplyDay(int day)
        {
            if (!ownsEnvironment || currentDay == day) return;
            currentDay = day;
            bool rainy = day == 2;
            windowBackground.enabled = !rainy && backgroundEnabled;
            rainBackground.gameObject.SetActive(rainy && backgroundEnabled);
            daylight.color = rainy ? sunColor * rainySunTint : sunColor;
            daylight.intensity = rainy ? sunIntensity * rainySunMultiplier : sunIntensity;
            daylight.shadowStrength = rainy ? shadowStrength * rainyShadowMultiplier : shadowStrength;
            RenderSettings.ambientSkyColor = rainy ? ambientSky * rainyAmbientTint : ambientSky;
            RenderSettings.ambientEquatorColor = rainy ? ambientEquator * rainyAmbientTint : ambientEquator;
            RenderSettings.ambientGroundColor = rainy ? ambientGround * rainyAmbientTint : ambientGround;
            RenderSettings.ambientIntensity = rainy ? ambientIntensity * rainyAmbientMultiplier : ambientIntensity;
            for (int i = 0; i < sunlightVolumes.Length; i++)
                if (sunlightVolumes[i] != null) sunlightVolumes[i].SetActive(!rainy && volumeStates[i]);
        }

        public void ResetPresentation()
        {
            if (ownsEnvironment)
            {
                if (windowBackground != null)
                {
                    windowBackground.sprite = originalSprite;
                    windowBackground.enabled = backgroundEnabled;
                }
                if (daylight != null)
                {
                    daylight.color = sunColor; daylight.intensity = sunIntensity;
                    daylight.shadowStrength = shadowStrength;
                }
                RenderSettings.ambientSkyColor = ambientSky;
                RenderSettings.ambientEquatorColor = ambientEquator;
                RenderSettings.ambientGroundColor = ambientGround;
                RenderSettings.ambientIntensity = ambientIntensity;
                for (int i = 0; i < sunlightVolumes.Length; i++)
                    if (sunlightVolumes[i] != null) sunlightVolumes[i].SetActive(volumeStates[i]);
            }
            ownsEnvironment = false; currentDay = -1;
            if (rainBackground != null)
            {
                rainBackground.gameObject.SetActive(false);
                rainBackground.transform.SetParent(null, false);
                Destroy(rainBackground.gameObject);
            }
            rainBackground = null;
            if (rainSprite != null) Destroy(rainSprite);
            rainSprite = null;
        }

        private void OnDisable() => ResetPresentation();
        private void OnDestroy() => ResetPresentation();
    }
}
