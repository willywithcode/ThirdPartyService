namespace ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Banner
{
    // Whether the MAX banner is on screen: loaded and asked to show. Each change is reported once,
    // since MAX raises a load on every refresh and a layout that moved on each one would jitter.
    // Not behind the MAX define, so it can be tested without the SDK.
    public sealed class MaxBannerVisibility
    {
        private bool shown;
        private bool announced;

        public bool Loaded  { get; private set; }
        public bool Visible => this.announced;

        // Each returns the new visibility when it changed, or null when it did not.
        public bool? SetLoaded()
        {
            this.Loaded = true;
            return this.Update();
        }

        public bool? SetShown(bool shown)
        {
            this.shown = shown;
            return this.Update();
        }

        private bool? Update()
        {
            var visible = this.Loaded && this.shown;
            if (visible == this.announced) return null;
            this.announced = visible;
            return visible;
        }
    }
}
