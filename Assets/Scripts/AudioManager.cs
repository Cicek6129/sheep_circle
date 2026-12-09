using UnityEngine;

namespace SheepCircle
{
    /// <summary>
    /// Plays the game's sound effects: the farm-wood pack in Assets/Audio/sfx
    /// (made by ArtSource/make_sfx.py, wired by SfxSetup). A clip left empty falls
    /// back to a generated tone, so the game is never silent.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Clips")]
        [SerializeField] AudioClip tapClip;
        [SerializeField] AudioClip releaseClip;
        [SerializeField] AudioClip placedClip;
        [SerializeField] AudioClip crashClip;
        [SerializeField] AudioClip levelCompleteClip;
        [SerializeField] AudioClip gameOverClip;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] float tapVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] float releaseVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] float placedVolume = 0.75f;
        [SerializeField, Range(0f, 1f)] float crashVolume = 1f;
        [SerializeField, Range(0f, 1f)] float jingleVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] float voiceVolume = 0.85f;
        [Tooltip("Each call is pitched up or down by up to this much, so a run of sheep do not all sound alike.")]
        [SerializeField, Range(0f, 0.2f)] float voicePitchSpread = 0.06f;
        [Tooltip("Lets the crash ring out before the game-over tune starts.")]
        [SerializeField] float gameOverDelay = 0.45f;

        // Each placed animal of a level rings one step higher on a pentatonic scale.
        static readonly int[] PlacedSteps = { 0, 2, 4, 7, 9, 12, 14, 16 };

        AudioSource source;     // one-shots
        AudioSource placed;     // its own source, so its pitch does not bend the others
        AudioSource jingle;     // level complete / game over: one at a time
        AudioSource voice;      // animal calls, with their own pitch

        public bool IsMuted { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            source = NewSource();
            placed = NewSource();
            jingle = NewSource();
            voice = NewSource();

            if (tapClip == null) tapClip = AudioGenerator.GenerateTapSound();
            if (releaseClip == null) releaseClip = tapClip;
            if (placedClip == null) placedClip = AudioGenerator.GenerateScoreSound();
            if (crashClip == null) crashClip = AudioGenerator.GenerateCrashSound();

            IsMuted = PlayerPrefs.GetInt("SheepCircle.Muted", 0) == 1;
        }

        AudioSource NewSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            return s;
        }

        public void ToggleSound()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt("SheepCircle.Muted", IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            if (IsMuted && jingle != null) jingle.Stop();
        }

        /// <summary>A button or menu tap.</summary>
        public void PlayTap()
        {
            if (!IsMuted) source.PlayOneShot(tapClip, tapVolume);
        }

        /// <summary>An animal sent out of the queue onto the ring.</summary>
        public void PlayRelease()
        {
            if (!IsMuted) source.PlayOneShot(releaseClip, releaseVolume);
        }

        /// <summary>An animal's own call as it heads onto the ring.</summary>
        public void PlayVoice(AudioClip clip)
        {
            if (IsMuted || clip == null) return;
            voice.pitch = 1f + Random.Range(-voicePitchSpread, voicePitchSpread);
            voice.PlayOneShot(clip, voiceVolume);
        }

        /// <summary>An animal placed safely; <paramref name="count"/> is how many
        /// are placed so far this level (1 for the first).</summary>
        public void PlayPlaced(int count)
        {
            if (IsMuted) return;
            int step = PlacedSteps[Mathf.Clamp(count - 1, 0, PlacedSteps.Length - 1)];
            placed.pitch = Mathf.Pow(2f, step / 12f);
            placed.PlayOneShot(placedClip, placedVolume);
        }

        /// <summary>Kept for older callers: a placed sound at the base pitch.</summary>
        public void PlayScore() => PlayPlaced(1);

        public void PlayCrash()
        {
            if (!IsMuted) source.PlayOneShot(crashClip, crashVolume);
        }

        public void PlayLevelComplete() => PlayJingle(levelCompleteClip, 0f);

        public void PlayGameOver() => PlayJingle(gameOverClip, gameOverDelay);

        /// <summary>Stops a jingle still playing, e.g. when the player retries at once.</summary>
        public void StopJingle()
        {
            if (jingle != null) jingle.Stop();
        }

        void PlayJingle(AudioClip clip, float delay)
        {
            if (IsMuted || clip == null) return;
            jingle.Stop();
            jingle.clip = clip;
            jingle.volume = jingleVolume;
            if (delay > 0f) jingle.PlayDelayed(delay);
            else jingle.Play();
        }
    }
}
