using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;
using System.Collections;

namespace MainMenu
{
    public class SettingsHandler : MonoBehaviour
    {
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private Canvas settingsCanvas;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private Toggle fullscreenToggle;

        [SerializeField] private Image settings;
        [SerializeField] private float endY = -496f;
        [SerializeField] private float startY = 0f;
        [SerializeField] private float duration = 0.2f;

        private List<Resolution> resolutions = new List<Resolution>();

        void Start()
        {
            BuildResolutionDropdown();

            LoadSettings();

            volumeSlider.onValueChanged.AddListener(SetVolume);
            resolutionDropdown.onValueChanged.AddListener(SetResolution);
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }

        private IEnumerator HideSettingsCoroutine()
        {
            settings.rectTransform.anchoredPosition = new Vector2(0, startY);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);

                float newY = Mathf.Lerp(startY, endY, t);
                settings.rectTransform.anchoredPosition = new Vector2(0f, newY);

                yield return null;
            }

            settings.rectTransform.anchoredPosition = new Vector2(0f, endY);
        }

        void LoadSettings()
        {
            float volume = PlayerPrefs.GetFloat("volume");
            int res_idx = PlayerPrefs.GetInt("resolution_index");
            bool isFullScreen = PlayerPrefs.GetInt("fullscreen") == 1;

            volumeSlider.SetValueWithoutNotify(volume);
            resolutionDropdown.SetValueWithoutNotify(res_idx);
            fullscreenToggle.SetIsOnWithoutNotify(isFullScreen);

            SetVolume(volume);
            SetResolution(res_idx);
            SetFullscreen(isFullScreen);
        }

        void BuildResolutionDropdown()
        {
            resolutions.Clear();
            List<string> options = new List<string>();

            foreach (Resolution res in Screen.resolutions)
            {
                if (resolutions.Exists(r => r.width == res.width && r.height == res.height)) continue;

                resolutions.Add(res);
                options.Add($"{res.width}x{res.height}");
            }

            resolutionDropdown.ClearOptions();
            resolutionDropdown.AddOptions(options);
        }

        public void SetFullscreen(bool isFullScreen)
        {
            Screen.fullScreen = isFullScreen;

            PlayerPrefs.SetInt("fullscreen", isFullScreen ? 1 : 0);
        }

        public void SetResolution(int index)
        {
            Resolution res = resolutions[index];
            Screen.SetResolution(res.width, res.height, Screen.fullScreen);

            PlayerPrefs.SetInt("resolution_index", index);
        }

        public void SetVolume(float value)
        {
            mixer.SetFloat("volume", value);

            PlayerPrefs.SetFloat("volume", value);
        }

        public void OnQuitSettingsButtonPressed()
        {
            StartCoroutine(HideSettingsCoroutine());
        }
    }
}