using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CityLife
{
    public enum GameState { Menu, Playing, Paused }

    /// <summary>Owns the high level game state, the wallet and the cursor.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public PlayerController player;
        public CameraController cameraRig;
        public MissionManager missions;
        public Transform playerSpawn;

        public GameState State { get; private set; }
        public int Money { get; private set; }
        public event Action<GameState> StateChanged;
        public event Action<int> MoneyChanged;

        void Awake()
        {
            Instance = this;
            Money = GameSettings.Money;
            Time.timeScale = 1f;
            Physics.defaultSolverIterations = 8;
            Physics.defaultSolverVelocityIterations = 2;
            if (FindObjectOfType<AudioManager>() == null) new GameObject("AudioManager").AddComponent<AudioManager>();
            GameSettings.ApplyAll();
        }

        void Start()
        {
            SetState(GameState.Menu);
        }

        void Update()
        {
            if (State == GameState.Playing && Input.GetKeyDown(KeyCode.Escape)) SetState(GameState.Paused);
        }

        public void StartGame()
        {
            if (player != null)
            {
                if (playerSpawn != null) player.Teleport(playerSpawn.position, playerSpawn.rotation);
                player.gameObject.SetActive(true);
            }
            SetState(GameState.Playing);
        }

        public void Resume() { SetState(GameState.Playing); }
        public void Pause() { SetState(GameState.Paused); }

        public void QuitToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void SetState(GameState s)
        {
            State = s;
            Time.timeScale = s == GameState.Paused ? 0f : 1f;
            bool lockCursor = s == GameState.Playing;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
            if (StateChanged != null) StateChanged(s);
        }

        public void AddMoney(int amount)
        {
            Money = Mathf.Max(0, Money + amount);
            GameSettings.Money = Money;
            PlayerPrefs.Save();
            if (MoneyChanged != null) MoneyChanged(Money);
        }
    }
}
