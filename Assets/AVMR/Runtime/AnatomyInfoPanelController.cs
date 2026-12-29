using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace AVMR.AnatomyViewer
{
    /// <summary>
    /// Updates the world-space anatomy information panel and plays matching spatial narration clips.
    /// </summary>
    public class AnatomyInfoPanelController : MonoBehaviour
    {
        [Serializable]
        struct NarrationEntry
        {
            public string title;
            public string body;
            public AudioClip clip;
        }

        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] AudioSource audioSource;
        [SerializeField] List<NarrationEntry> narrations = new();

        public int NarrationCount => narrations != null ? narrations.Count : 0;

        void OnDisable()
        {
            StopNarration();
        }

        /// <summary>
        /// Displays the given heading and description, then plays the matching narration clip if available.
        /// </summary>
        public void UpdatePanel(string title, string body)
        {
            if (titleText != null)
                titleText.text = title ?? string.Empty;

            if (bodyText != null)
                bodyText.text = body ?? string.Empty;

            PlayNarration(title, body);
        }

        /// <summary>
        /// Stops any currently playing narration audio clip.
        /// </summary>
        public void StopNarration()
        {
            if (audioSource != null && audioSource.isPlaying)
                audioSource.Stop();
        }

        void PlayNarration(string title, string body)
        {
            if (audioSource == null)
                return;

            StopNarration();

            if (narrations == null || narrations.Count == 0 || string.IsNullOrEmpty(title))
                return;

            AudioClip titleFallback = null;
            for (var i = 0; i < narrations.Count; i++)
            {
                var narration = narrations[i];
                if (narration.clip == null)
                    continue;

                if (!string.Equals(narration.title, title, StringComparison.Ordinal))
                    continue;

                if (string.Equals(narration.body, body, StringComparison.Ordinal))
                {
                    audioSource.clip = narration.clip;
                    audioSource.Play();
                    return;
                }

                titleFallback ??= narration.clip;
            }

            if (titleFallback != null)
            {
                audioSource.clip = titleFallback;
                audioSource.Play();
            }
        }
    }
}
