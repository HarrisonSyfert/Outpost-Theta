using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// The menu scene owns only presentation; gameplay initializes when Testing is loaded.
public class MainMenuController : MonoBehaviour
{
    public const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string GameScenePath = "Assets/Scenes/Testing.unity";
    private bool controlsOpen, infoOpen, loading;
    private int infoTab;
    private Vector2 controlsScroll, infoScroll;
    private Texture2D background, panel, accent, normal, hover, pressed;
    private Texture2D menuArtwork;
    private GUIStyle titleStyle, subtitleStyle, buttonStyle, labelStyle, controlsStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterMenu()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != ScenePath || FindFirstObjectByType<MainMenuController>() != null) return;
        GameObject menu = new GameObject("Main Menu");
        menu.AddComponent<MainMenuController>();
        if (Camera.main == null)
        {
            GameObject cameraObject = new GameObject("Menu Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.055f, 0.075f);
        }
    }

    private void Awake()
    {
        Time.timeScale = 1f;
        menuArtwork = Resources.Load<Texture2D>("UI/Outpost Menu Background");
        if (FindFirstObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
        AudioClip theme = Resources.Load<AudioClip>("Audio/Music/Main Menu Theme");
        if (theme == null) return;
        AudioSource music = gameObject.AddComponent<AudioSource>();
        music.clip = theme;
        music.loop = true;
        music.spatialBlend = 0f;
        music.volume = 0.35f;
        music.Play();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (infoOpen) infoOpen = false;
            else if (controlsOpen) controlsOpen = false;
        }
    }

    private static Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private void EnsureStyles()
    {
        if (titleStyle != null) return;
        background = MakeTexture(new Color(0.025f, 0.055f, 0.075f));
        panel = MakeTexture(new Color(0.045f, 0.09f, 0.12f, 0.98f));
        accent = MakeTexture(new Color(0.14f, 0.55f, 0.62f));
        normal = MakeTexture(new Color(0.09f, 0.17f, 0.21f));
        hover = MakeTexture(new Color(0.14f, 0.31f, 0.36f));
        pressed = MakeTexture(new Color(0.19f, 0.43f, 0.47f));
        Color text = new Color(0.85f, 0.94f, 0.94f);
        titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.065f), 28, 58) };
        titleStyle.normal.textColor = new Color(0.53f, 0.89f, 0.92f);
        subtitleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
        subtitleStyle.normal.textColor = new Color(0.52f, 0.72f, 0.74f);
        buttonStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 18 };
        buttonStyle.normal.background = normal; buttonStyle.hover.background = hover;
        buttonStyle.active.background = pressed; buttonStyle.focused.background = normal;
        buttonStyle.normal.textColor = buttonStyle.hover.textColor = buttonStyle.active.textColor = buttonStyle.focused.textColor = text;
        labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 20 };
        labelStyle.normal.textColor = text;
        controlsStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 15, richText = true };
        controlsStyle.normal.textColor = text;
    }

    private void OnGUI()
    {
        EnsureStyles();
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), background);
        if (menuArtwork != null) GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), menuArtwork, ScaleMode.ScaleAndCrop);
        float width = Mathf.Min(430f, Screen.width - 40f);
        float left = (Screen.width - width) * 0.5f;
        float titleY = Mathf.Max(28f, Screen.height * 0.12f);
        GUIStyle fittedTitle = new GUIStyle(titleStyle);
        while (fittedTitle.fontSize > 24 && fittedTitle.CalcSize(new GUIContent("OUTPOST: THETA")).x > width)
            fittedTitle.fontSize--;
        GUI.Label(new Rect(left, titleY, width, 76f), "OUTPOST: THETA", fittedTitle);
        GUI.Label(new Rect(left, titleY + 70f, width, 26f), "DEFEND THE CORE", subtitleStyle);
        GUI.DrawTexture(new Rect(left, titleY + 105f, width, 2f), accent);

        float buttonY = Mathf.Max(titleY + 135f, Screen.height * 0.38f);
        float buttonWidth = Mathf.Min(310f, width);
        float x = (Screen.width - buttonWidth) * 0.5f;
        bool previousEnabled = GUI.enabled;
        GUI.enabled = previousEnabled && !controlsOpen && !infoOpen && !loading;
        if (UIButtonSound.Button(new Rect(x, buttonY, buttonWidth, 48f), "Start", buttonStyle) && !loading)
            StartCoroutine(StartGame());
        if (UIButtonSound.Button(new Rect(x, buttonY + 60f, buttonWidth, 48f), "Controls", buttonStyle))
        {
            controlsOpen = true;
            controlsScroll = Vector2.zero;
        }
        if (UIButtonSound.Button(new Rect(x, buttonY + 120f, buttonWidth, 48f), "Info", buttonStyle)) { infoOpen = true; infoTab = 0; infoScroll = Vector2.zero; }
        if (UIButtonSound.Button(new Rect(x, buttonY + 180f, buttonWidth, 48f), "Quit", buttonStyle)) Quit();
        GUI.enabled = previousEnabled;

        if (controlsOpen) DrawControls();
        if (infoOpen) DrawInfo();
    }

    private void DrawControls()
    {
        float width = Mathf.Min(620f, Screen.width - 40f);
        float height = Mathf.Min(470f, Screen.height - 40f);
        Rect box = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        GUI.DrawTexture(box, panel);
        GUI.DrawTexture(new Rect(box.x, box.y, box.width, 2f), accent);
        GUI.DrawTexture(new Rect(box.x, box.yMax - 2f, box.width, 2f), accent);
        GUI.DrawTexture(new Rect(box.x, box.y, 2f, box.height), accent);
        GUI.DrawTexture(new Rect(box.xMax - 2f, box.y, 2f, box.height), accent);
        GUI.Label(new Rect(box.x + 15f, box.y + 12f, box.width - 30f, 30f), "CONTROLS", labelStyle);
        string text = "<b>CAMERA</b>\nW / A / S / D  —  Move the camera\nMouse wheel  —  Zoom in and out\nHold right mouse and move  —  Rotate the camera\n\n" +
            "<b>BUILDING AND COMMANDS</b>\nLeft click  —  Place the selected structure or choose a unit destination\nR  —  Rotate the structure before placing it\nTower / Research  —  Open or close their menus\nRemove Structure  —  Select a structure to remove\nWave controls  —  Start, pause, or resume a wave\nEscape  —  Open or close the pause menu\n\n" +
            "<b>TESTING SHORTCUTS</b>\nF8  —  Advance the wave counter by five between waves\nF9  —  Add supplies for testing";
        Rect viewport = new Rect(box.x + 22f, box.y + 50f, box.width - 44f, Mathf.Max(30f, box.height - 112f));
        float contentWidth = Mathf.Max(20f, viewport.width - 20f);
        float contentHeight = controlsStyle.CalcHeight(new GUIContent(text), contentWidth);
        controlsScroll = GUI.BeginScrollView(viewport, controlsScroll, new Rect(0f, 0f, contentWidth, contentHeight));
        GUI.Label(new Rect(0f, 0f, contentWidth, contentHeight), text, controlsStyle);
        GUI.EndScrollView();
        if (UIButtonSound.Button(new Rect(box.center.x - 75f, box.yMax - 50f, 150f, 32f), "Back", buttonStyle)) controlsOpen = false;
    }

    private void DrawInfo()
    {
        float width = Mathf.Min(720f, Screen.width - 40f);
        float height = Mathf.Min(560f, Screen.height - 40f);
        Rect box = new Rect((Screen.width - width) * .5f, (Screen.height - height) * .5f, width, height);
        GUI.DrawTexture(box, panel);
        GUI.DrawTexture(new Rect(box.x, box.y, box.width, 2f), accent);
        GUI.DrawTexture(new Rect(box.x, box.yMax - 2f, box.width, 2f), accent);
        GUI.DrawTexture(new Rect(box.x, box.y, 2f, box.height), accent);
        GUI.DrawTexture(new Rect(box.xMax - 2f, box.y, 2f, box.height), accent);
        GUI.Label(new Rect(box.x + 15f, box.y + 10f, box.width - 30f, 30f), "FIELD GUIDE", labelStyle);
        string[] tabs = { "Basics", "Enemies", "Towers", "Research" };
        float tabWidth = (box.width - 50f) / tabs.Length;
        GUIStyle tabStyle = new GUIStyle(buttonStyle) { fontSize = Mathf.Clamp(Mathf.RoundToInt(tabWidth / 8f), 10, 15) };
        for (int i = 0; i < tabs.Length; i++)
        {
            string label = i == infoTab ? "[ " + tabs[i] + " ]" : tabs[i];
            if (UIButtonSound.Button(new Rect(box.x + 20f + i * (tabWidth + 3f), box.y + 46f, tabWidth, 30f), label, tabStyle))
            { infoTab = i; infoScroll = Vector2.zero; }
        }
        string text = InfoText(infoTab);
        Rect viewport = new Rect(box.x + 22f, box.y + 86f, box.width - 44f, Mathf.Max(30f, box.height - 148f));
        float contentWidth = Mathf.Max(20f, viewport.width - 20f);
        float contentHeight = controlsStyle.CalcHeight(new GUIContent(text), contentWidth);
        infoScroll = GUI.BeginScrollView(viewport, infoScroll, new Rect(0f, 0f, contentWidth, contentHeight));
        GUI.Label(new Rect(0f, 0f, contentWidth, contentHeight), text, controlsStyle);
        GUI.EndScrollView();
        if (UIButtonSound.Button(new Rect(box.center.x - 75f, box.yMax - 50f, 150f, 32f), "Back", buttonStyle)) infoOpen = false;
    }

    public static string InfoText(int tab)
    {
        switch (tab)
        {
            case 0: return "<b>THE OBJECTIVE</b>\nDefend the HQ against 50 waves. After wave 50, restart or continue in unlimited mode. If the HQ is destroyed, the game ends.\n\n" +
                "<b>BUILDING</b>\nSpend supplies on attack, support and defense structures. Tower and defense capacities both start at 10. Civil Enlistment adds 10 tower capacity; 3D Fabrication adds 5 defense capacity. A path from the spawn to the HQ must remain open.\n\n" +
                "<b>TERRAIN</b>\nEnemies move around hills and mountains. Build on flat hilltops; mountains cannot be built on. Lasers, railguns, autocannons, arc emitters and hover tanks require a hill edge. Breachers cannot attack hilltop structures.\n\n" +
                "<b>SUPPLIES AND WAVES</b>\nEarn supplies from defeated enemies and Requisition Hubs. Start or pause waves using the control beneath the wave counter. The HQ gains 2% maximum health and heals 5% of its maximum after each completed wave.";
            case 1: return "<b>ALIEN CRAWLER — WAVE 1</b>\nBasic ground attacker that travels toward the HQ and attacks structures blocking its route.\n\n" +
                "<b>BREACH BEAST — WAVE 5</b>\nRare early attacker that hunts reachable ground-level towers. It has high health, cannot attack hilltop structures, and becomes more common as waves progress.\n\n" +
                "<b>SPEWER — WAVE 15</b>\nFires acid at a random eligible tower in range while moving toward the HQ. It attacks blocked paths and the HQ in melee.\n\n" +
                "<b>STEALTH STALKER — WAVE 20</b>\nA cloaked attacker with Breacher-level health that can only be targeted while marked by a Tachyon Sensor.\n\n" +
                "<b>SWARM LORD — WAVE 30</b>\nA heavily armored mini-boss with high health and melee damage that advances on the HQ.\n\n" +
                "<b>SWARM EMPEROR — WAVE 40</b>\nA larger, tougher boss with extremely high damage. Both bosses resist most attacks, but remain vulnerable to tanks and airships. They become more common in later waves.";
            case 2: return "<b>ATTACK</b>\nLaser Turret — Prioritizes lower-ranking enemies.\nRailgun — Long-range, slow-firing weapon that targets elite enemies.\nPlasma Grenade — Launches an area-damage projectile.\nArc Emitter — Damages nearby enemies and applies burning.\nAutocannon — Winds up and attacks enemies furthest along the route.\nPlasma Artillery — Use the Artillery tab to set a firing cell; it fires there during waves.\nLaunch Pad — Deploys one airship with cannons and swarmer missiles; upgrades include an elite-targeting warhead.\nVehicle Foundry — Deploys hover tanks that can be repositioned, recalled and upgraded.\n\n" +
                "<b>SUPPORT</b>\nTachyon Sensor — Marks nearby cloaked enemies, revealing them and increasing damage they take.\nBioChemical — Heals nearby damaged structures, prioritizing the lowest health; it cannot heal itself, tanks or airships.\nCivil Enlistment — Increases tower capacity.\n3D Fabrication — Increases defense capacity.\nRequisition Hub — Pays 25 supplies per completed wave before research.\nResearch Lab — Unlocks and expands research upgrades.\n\n" +
                "<b>DEFENSES</b>\nBarricade — Blocks enemy movement and can be attacked.\nPlasma Fence — Slows enemies and wears down while they are inside its field.";
            default: return "<b>RESEARCH LABS</b>\nBuild a Research Lab to open the Research tab. Each lab allows three levels of every individual upgrade. Additional labs add three more levels to each upgrade.\n\n" +
                "<b>UPGRADES PER LEVEL</b>\nBarrier and fence durability: +25\nTower fire rate: +5%\nTower damage: +2.5%\nBioChemical healing: +10%\nRequisition income: +10%\n\n" +
                "Income research costs 300 supplies for the first level and 150 more for each later level. Other upgrades cost the amount shown on their buttons.\n\n" +
                "<b>LOSING A LAB</b>\nPurchased research is saved. Levels above the remaining capacity are paused and become active again when capacity is restored.";
        }
    }

    private IEnumerator StartGame()
    {
        loading = true;
        yield return null;
        SceneManager.LoadScene(GameScenePath, LoadSceneMode.Single);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDestroy()
    {
        if (background != null) Destroy(background);
        if (panel != null) Destroy(panel);
        if (accent != null) Destroy(accent);
        if (normal != null) Destroy(normal);
        if (hover != null) Destroy(hover);
        if (pressed != null) Destroy(pressed);
    }
}
