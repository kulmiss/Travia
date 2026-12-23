using System;
using System.IO;
using Travia.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Travia
{
    /// <summary>Starts the game and holds its parts together. There is no scene to set up: everything is made here.</summary>
    public sealed class App : MonoBehaviour
    {
        public Progress P { get; private set; } public QuestionBank Bank { get; private set; } public World World { get; private set; } public Sound Sound { get; private set; } public Screens Screens { get; private set; } public UIDocument Doc { get; private set; }
        /// <summary>Tests set this to keep the player's real progress out of the way.</summary>
        public static string SaveFile; public static Func<DateTime> Clock = () => DateTime.Now; public static int Today => Journey.DayNumber(Clock());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (FindAnyObjectByType<App>() == null && !Application.isBatchMode) new GameObject("Travia").AddComponent<App>(); }

        void Awake()
        {
            DontDestroyOnLoad(gameObject); Application.targetFrameRate = 60; Input.backButtonLeavesApp = false;
            Words.Read(Resources.Load<TextAsset>("Text/qoraallo").text); Bank = QuestionBank.Read(Resources.Load<TextAsset>("Text/suaalo").text, Pictures.Names()); foreach (var p in Bank.Problems) Debug.LogWarning("suaalo.txt: " + p);
            P = new Progress(Load()); World = new GameObject("World").AddComponent<World>(); World.transform.SetParent(transform, false); World.Build(); World.Camel.Dress(P.D.outfit); Sound = gameObject.AddComponent<Sound>(); Sound.Set(P.D);
            Doc = gameObject.AddComponent<UIDocument>(); Doc.panelSettings = Resources.Load<PanelSettings>("Ui/Panel"); Screens = new Screens(this, Doc.rootVisualElement); int saved = P.CheckStreak(Today); Screens.Start(); if (saved > 0) Screens.Toast(Words.T("streak.saved")); Save();
        }
        // An action hears every keyboard, and also a press and release within one frame, as the back gesture sends them.
        InputAction _back; bool _goBack;
        void OnEnable() { _back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape"); _back.performed += _ => _goBack = true; _back.Enable(); }
        void OnDisable() { _back?.Dispose(); _back = null; }
        void Update()
        {
            float dt = Time.unscaledDeltaTime; World.Tick(dt); Screens.Tick(Mathf.Min(dt, 1)); KeepSmooth(dt); if (_goBack) { _goBack = false; Screens.Back(); }
        }
        float _slow; int _frames, _step;
        /// <summary>When a phone cannot keep up, the 3D picture gets a little less sharp. Texts stay sharp.</summary>
        void KeepSmooth(float dt)
        {
            if (Application.isEditor || _step == 3 || Time.realtimeSinceStartup < 4 || dt > .2f) return; _slow += dt; if (++_frames < 120) return; float each = _slow / _frames; _slow = 0; _frames = 0; if (each < 1 / 40f) return;
            var u = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; _step++; u.msaaSampleCount = _step < 3 ? 2 : 1; u.renderScale = 1 - _step * .13f;
        }
        void OnApplicationPause(bool away) { if (Screens == null) return; if (away) Save(); else Screens.Returned(); }
        void OnApplicationQuit() { if (P != null) Save(); }

        // ---------- saving ----------
        static string FilePath => SaveFile ?? Path.Combine(Application.persistentDataPath, "travia.json");
        static PlayerData Load()
        {
            foreach (var f in new[] { FilePath, FilePath + ".bak" }) try { if (File.Exists(f)) { var d = JsonUtility.FromJson<PlayerData>(File.ReadAllText(f)); if (d != null) return d; } } catch (Exception e) { Debug.LogWarning("Save file: " + e.Message); }
            return new PlayerData();
        }
        public void Save()
        {
            try { string f = FilePath, tmp = f + ".new"; File.WriteAllText(tmp, JsonUtility.ToJson(P.D)); if (File.Exists(f)) { File.Copy(f, f + ".bak", true); File.Delete(f); } File.Move(tmp, f); } catch (Exception e) { Debug.LogWarning("Saving: " + e.Message); }
        }
    }
}
