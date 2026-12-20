using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Zenject;

public sealed class GameplayInterface : MonoBehaviour
{
    [SerializeField] private GameObject menuRoot;
    [SerializeField] private Text menuTitle;
    [SerializeField] private Button primaryButton;
    [SerializeField] private Text primaryButtonLabel;
    [SerializeField] private Button quitButton;
    [SerializeField] private Text healthLabel;
    [SerializeField] private Text weaponLabel;
    [SerializeField] private GameObject crosshair;

    private PlayerHealth _health;
    private WeaponInventory _inventory;
    private bool _started;
    private bool _paused;
    private bool _playerDead;
    private bool _levelComplete;
    private float _nextEnemyCheck;
    private System.Action _primaryAction;

    [Inject]
    private void Construct(PlayerHealth health, WeaponInventory inventory)
    {
        _health = health;
        _inventory = inventory;
    }

    private void OnDisable()
    {
        if (_health != null)
        {
            _health.Died -= OnPlayerDied;
        }

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Start()
    {
        if (_health != null)
        {
            _health.Died += OnPlayerDied;
        }

        if (primaryButton != null)
        {
            primaryButton.onClick.AddListener(OnPrimaryButtonClicked);
        }

        if (quitButton != null)
        {
            quitButton.onClick.AddListener(QuitGame);
        }

        Time.timeScale = 0f;
        ShowCursor(true);
        SetCrosshair(false);
        SetHudVisible(false);
        ShowMenu(SceneManager.GetActiveScene().name, "Start", StartGame, true);
        UpdateHud();
    }

    private void Update()
    {
        if (_started && !_playerDead && !_levelComplete &&
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            _paused = !_paused;
            Time.timeScale = _paused ? 0f : 1f;
            ShowCursor(_paused);
            SetCrosshair(!_paused);

            if (_paused)
            {
                ShowMenu("PAUSED", "RESUME", ResumeGame, false);
            }
            else if (menuRoot != null)
            {
                menuRoot.SetActive(false);
            }
        }

        if (_started && !_playerDead && !_levelComplete && Time.unscaledTime >= _nextEnemyCheck)
        {
            _nextEnemyCheck = Time.unscaledTime + 0.5f;
            if (Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Length == 0)
            {
                _levelComplete = true;
                Time.timeScale = 0f;
                ShowCursor(true);
                SetCrosshair(false);

                string nextButton = SceneManager.GetActiveScene().buildIndex + 1 < SceneManager.sceneCountInBuildSettings
                    ? "NEXT LEVEL"
                    : "RETURN TO TITLE";
                ShowMenu("LEVEL CLEARED", nextButton, LoadNextLevel, true);
            }
        }

        if (_started)
        {
            UpdateHud();
        }
    }

    private void UpdateHud()
    {
        if (healthLabel != null)
        {
            healthLabel.text = $"HEALTH  {(_health != null ? _health.Current : 0):0}";
        }

        if (weaponLabel != null)
        {
            WeaponConfig weapon = _inventory != null ? _inventory.CurrentWeapon : null;
            int ammo = weapon != null ? _inventory.GetAmmo(weapon.Ammo) : 0;
            weaponLabel.text = weapon != null ? $"{weapon.DisplayName.ToUpper()}  {ammo}" : "NO WEAPON";
        }
    }

    private void ShowMenu(string title, string buttonText, System.Action buttonAction, bool showQuit)
    {
        if (menuRoot != null)
        {
            menuRoot.SetActive(true);
        }

        if (menuTitle != null)
        {
            menuTitle.text = title;
        }

        if (primaryButtonLabel != null)
        {
            primaryButtonLabel.text = buttonText;
        }

        if (quitButton != null)
        {
            quitButton.gameObject.SetActive(showQuit);
        }

        _primaryAction = buttonAction;
    }

    private void OnPrimaryButtonClicked()
    {
        _primaryAction?.Invoke();
    }

    private void StartGame()
    {
        _started = true;
        _paused = false;
        Time.timeScale = 1f;
        ShowCursor(false);
        SetCrosshair(true);
        SetHudVisible(true);

        if (menuRoot != null)
        {
            menuRoot.SetActive(false);
        }

        UpdateHud();
    }

    private void ResumeGame()
    {
        _paused = false;
        Time.timeScale = 1f;
        ShowCursor(false);
        SetCrosshair(true);

        if (menuRoot != null)
        {
            menuRoot.SetActive(false);
        }
    }

    private void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void LoadNextLevel()
    {
        int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
        if (nextIndex < SceneManager.sceneCountInBuildSettings)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(nextIndex);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }

    private void OnPlayerDied()
    {
        _playerDead = true;
        Time.timeScale = 0f;
        ShowCursor(true);
        SetCrosshair(false);
        ShowMenu("YOU DIED", "RESTART", RestartLevel, true);
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ShowCursor(bool visible)
    {
        Cursor.visible = visible;
        Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
    }

    private void SetCrosshair(bool visible)
    {
        if (crosshair != null)
        {
            crosshair.SetActive(visible);
        }
    }

    private void SetHudVisible(bool visible)
    {
        if (healthLabel != null)
        {
            healthLabel.gameObject.SetActive(visible);
        }

        if (weaponLabel != null)
        {
            weaponLabel.gameObject.SetActive(visible);
        }
    }
}
