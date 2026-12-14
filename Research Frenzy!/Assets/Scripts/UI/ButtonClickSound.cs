using GameLogic;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Plays one click sound whenever a UI button is clicked, at the Clicks volume from the Sound panel.
    /// Put it on the UIRoot object in the UI scene (next to UIInitializer), then drag a sound into Click Sound.
    /// It adds its own AudioSource if the object doesn't have one.
    /// ButtonClicks (in the same folder) is what notices the clicks; this only plays the sound.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class ButtonClickSound : MonoBehaviour
    {
        [Tooltip("The sound for every UI button. Leave empty for no click.")]
        [SerializeField] private AudioClip clickSound;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;   // 2D: the same volume wherever the camera is
        }

        // a static event, so unsubscribe when this goes away or it would be called on a destroyed object
        private void OnEnable() => ButtonClicks.ButtonClicked += PlayClick;
        private void OnDisable() => ButtonClicks.ButtonClicked -= PlayClick;

        private void PlayClick()
        {
            if (clickSound != null && source != null)
                source.PlayOneShot(clickSound, SoundSettings.Clicks);
        }
    }
}
