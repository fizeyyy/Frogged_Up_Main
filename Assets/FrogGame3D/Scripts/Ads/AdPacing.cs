namespace FroggedUp
{
    /// <summary>Keeps interstitials rare. All times are in seconds and come from the caller.</summary>
    public class AdPacing
    {
        private readonly AdConfig config;
        private float lastShown, runSeconds;
        private int runs;
        private bool watched;

        /// <param name="now">The start of the game counts like an ad, so nobody is greeted with one.</param>
        public AdPacing(AdConfig adConfig, float now)
        {
            config = adConfig;
            lastShown = now;
        }

        public void StartRun()
        {
            watched = false;
            runSeconds = 0;
        }

        /// <summary>Only for the normal game. Battles that are not reported are never followed by an ad.</summary>
        public void EndRun(float seconds)
        {
            runs++;
            runSeconds = seconds;
        }

        /// <summary>Whoever chose to watch an ad in this run has seen enough.</summary>
        public void Watched() => watched = true;

        public bool IsDue(float now) => !watched && runs >= config.runsBetween && runSeconds > 0 && runSeconds >= config.minimumRunSeconds
            && now - lastShown >= config.secondsBetween;

        public void Shown(float now)
        {
            runs = 0;
            lastShown = now;
        }
    }
}
