using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public enum GameState { Menu, Playing, Paused, Won, Lost }

public class Game : MonoBehaviour
{
    public static Game I;
    public static GameState State;
    public static MapInfo Map;
    public static Survivor Player;
    static bool armed;
    public static bool LeftSafeRoom, ElevatorCalled, Boarding;
    public static float ElevatorTime, Clock;
    public static readonly int[] Kills = new int[4];
    public static int Chosen;
    public static float Torch = 0.5f, Bob = 0.5f, Fov = 55;
    public static bool Overlay;
    const float ElevatorWait = 90;
    Director director;
    NavMeshData nav;
    NavMeshDataInstance navInstance;
    Vector3 liftHome;
    float board;
    AudioSource motor;

    void Awake()
    {
        I = this;
        State = GameState.Menu;
        LeftSafeRoom = ElevatorCalled = Boarding = false;
        armed = false;
        ElevatorTime = ElevatorWait;
        Clock = 0;
        Player = null;
        Time.timeScale = 1;
        for (int i = 0; i < 4; i++) Kills[i] = 0;
        Chosen = PlayerPrefs.GetInt("survivor", 0);
        GameInput.sensitivity = PlayerPrefs.GetFloat("sens", 0.09f);
        AudioListener.volume = PlayerPrefs.GetFloat("volume", 0.8f);
        Map = FindAnyObjectByType<MapInfo>();
        Repair();
        Torch = PlayerPrefs.GetFloat("torch", 0.5f);
        Bob = PlayerPrefs.GetFloat("bob", 0.5f);
        Fov = PlayerPrefs.GetFloat("fov", 55);
        Physics.IgnoreLayerCollision(Layers.Survivor, Layers.Survivor);
        Physics.IgnoreLayerCollision(Layers.Survivor, Layers.Item);
        gameObject.AddComponent<Sfx>();
        for (int i = 0; i < 4; i++) Sfx.Levels[i] = PlayerPrefs.GetFloat("bus" + i, i == 3 ? 0.8f : 1);
        Keys.Load();
        Overlay = false;
        Net.Boot();
        gameObject.AddComponent<Fx>();
        Rack("balta", 17.43f, 0.515f, 4.75f, 0);
        Rack("pala", -18, 1.185f, 37.6f, 12);
        Rack("katana", 9.8f, 0.815f, 56.8f, 38);
        Rack("balta", 70, 5.765f, 221, -30);
        Mall.Build(Map);
        if (!Mall.On)
        {
            Rack("civi", -18, 1.21f, 38.6f, 70, true);
            Rack("arbalet", -9.2f, 0.86f, 55.2f, 25, true);
        }
        Rack("tufek", 11, 0.86f, 103, 40, true);
        Rack("alev", 10.6f, 0.86f, 104, -20, true);
        Rack("matkap", 70.6f, 5.85f, 222.2f, 15, true);
        gameObject.AddComponent<Instancer>().Build(Map);
        gameObject.AddComponent<LightRig>().Build(Map);
        director = gameObject.AddComponent<Director>();
        gameObject.AddComponent<PlayerView>();
        gameObject.AddComponent<Ambience>();
        gameObject.AddComponent<Mood>();
        gameObject.AddComponent<Score>();
        gameObject.AddComponent<Walls>();
        gameObject.AddComponent<Vision>();
        Lang.Load();
        Bark.Reset();
        Talk.Reset();
        gameObject.AddComponent<Hud>();
        liftHome = Map.lift.position;
        Map.lift.position = liftHome + Vector3.up * 13.5f;
        BuildNav();
        gameObject.AddComponent<Radar>();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    static void Repair()
    {
        foreach (Transform group in Map.transform)
            foreach (Transform t in group)
            {
                var g = t.gameObject;
                string n = t.name.Split(' ')[0];
                if (n == "shotgun" || n == "rifle" || n == "medkit" || n == "dynamite" || n == "ammobox")
                {
                    var p = g.GetComponent<Pickup>();
                    if (p == null) p = g.AddComponent<Pickup>();
                    if (string.IsNullOrEmpty(p.kind)) p.kind = n == "ammobox" ? "ammo" : n;
                    if (n == "shotgun" || n == "rifle") Renew(t, n == "rifle" ? WeaponDef.Rifle : WeaponDef.Shotgun);
                }
                else if (n == "safedoor") Need<SafeDoor>(g);
                else if (n == "fuelbarrel") Need<FuelBarrel>(g);
                else if (n == "generator") Need<Generator>(g);
            }
    }

    static void Renew(Transform t, WeaponDef d)
    {
        if (!Bank.Has(d.model)) return;
        foreach (var r in t.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var g = Bank.Make(d.model, t);
        g.transform.localPosition = new Vector3(0, 0.07f, 0);
        Layers.Set(g, Layers.Item);
        new Gun(g.transform);
    }

    public static void Rack(string kind, float x, float y, float z, float yaw, bool gun = false)
    {
        if (!Bank.Has(kind)) return;
        var g = gun ? new GameObject(kind) : Bank.Make(kind, null);
        if (gun) new Gun(Bank.Make(kind, g.transform).transform);
        g.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 90));
        Layers.Set(g, Layers.Item);
        var p = g.AddComponent<Pickup>();
        p.kind = kind;
        p.single = gun;
    }

    static void Need<T>(GameObject g) where T : Component
    {
        if (g.GetComponent<T>() == null) g.AddComponent<T>();
    }

    void OnDestroy() => navInstance.Remove();

    void BuildNav()
    {
        var sources = new List<NavMeshBuildSource>();
        var area = Mall.On ? new Bounds(new Vector3(35, 20, 52), new Vector3(170, 90, 430)) : new Bounds(new Vector3(35, 20, 105), new Vector3(170, 90, 320));
        NavMeshBuilder.CollectSources(area, Layers.WorldMask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
        sources.RemoveAll(s => s.component != null && (s.component.transform.IsChildOf(Map.lift) || s.component.GetComponentInParent<SafeDoor>() != null));
        var set = NavMesh.GetSettingsByIndex(0);
        set.agentRadius = 0.34f;
        set.agentHeight = 1.8f;
        set.agentClimb = 0.45f;
        set.agentSlope = 42;
        set.minRegionArea = 4;
        nav = NavMeshBuilder.BuildNavMeshData(set, sources, area, Vector3.zero, Quaternion.identity);
        navInstance = NavMesh.AddNavMeshData(nav);
    }

    public static void Begin()
    {
        PlayerPrefs.SetInt("survivor", Chosen);
        bool bots = Net.On ? Net.Bots : PlayerPrefs.GetInt("bots", 1) == 1;
        for (int i = 0; i < 4; i++)
        {
            bool me = Net.Mine(i), human = Net.Human(i) && !me;
            if (!me && !human && !bots) continue;
            var s = Survivor.Spawn(i, Map.start[i], -90, me, human || Net.Guest && !me);
            if (i == Chosen) Player = s;
        }
        State = GameState.Playing;
        if (!Net.Guest) I.director.Populate();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Director.Say(Mall.On ? "Alışveriş merkezinden çık. Otopark üst katın arkasında." : "Silahını al, kapıyı aç.");
        Talk.Scene("baslangic");
        if (Mall.On) Talk.Scene("avm");
    }

    public static void LeaveSafeRoom()
    {
        if (LeftSafeRoom) return;
        LeftSafeRoom = true;
        if (Mall.On) return;
        Armed();
    }

    public static void Armed()
    {
        if (armed) return;
        armed = true;
        foreach (var s in Survivor.All)
        {
            if (s.isPlayer || s.remote || Net.Human(s.id) || s.primary != null) continue;
            s.primary = new Weapon(s.id % 2 == 0 ? WeaponDef.Rifle : WeaponDef.Shotgun);
            s.usePistol = false;
            s.Equip();
        }
        Director.Say("Madendeki asansöre ulaş.");
        Score.Cue("cue_out", 0.8f);
        Talk.Scene("cikis");
    }

    public static void CallElevator()
    {
        ElevatorCalled = true;
        Director.Say("Asansör gelene kadar dayan.");
        Talk.Scene("asansor");
        Director.Finale();
        I.motor = Sfx.Loop("loop_elevator", Map.lift.position, 0.9f, 55, Bus.Effect);
    }

    public static void Pause(bool on)
    {
        if (Net.On)
        {
            Overlay = on;
            Talk.Close();
            Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = on;
            return;
        }
        State = on ? GameState.Paused : GameState.Playing;
        Talk.Close();
        Time.timeScale = on ? 0 : 1;
        AudioListener.pause = on;
        Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = on;
    }

    public static void CheckLost()
    {
        bool up = false;
        foreach (var s in Survivor.All) if (s.life == Life.Up || s.Alone) up = true;
        if (up && Player.Alive) return;
        if (up) return;
        End(GameState.Lost, "lose");
    }

    public static void Finish(GameState s) => End(s, s == GameState.Won ? "win" : "lose", true);

    static void End(GameState s, string sound, bool told = false)
    {
        if (Net.Guest && !told) return;
        if (State == GameState.Won || State == GameState.Lost) return;
        State = s;
        Overlay = false;
        Net.End(s);
        Sfx.Music(null);
        Sfx.Cue(sound, 0.9f);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public static void Restart()
    {
        Net.Restart();
        Time.timeScale = 1;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex < 0 ? 0 : SceneManager.GetActiveScene().buildIndex);
    }

    void Update()
    {
        Keys.Listen();
        if (GameInput.Escape && (State == GameState.Playing || State == GameState.Paused)) Pause(State == GameState.Playing && !Overlay);
        if (State == GameState.Won) { Map.lift.position += Vector3.up * Time.deltaTime * 1.5f; return; }
        if (State != GameState.Playing) return;
        Clock += Time.deltaTime;
        bool allDown = Survivor.All.Count > 0;
        foreach (var s in Survivor.All) if (s.life == Life.Up || s.Alone) allDown = false;
        if (allDown) End(GameState.Lost, "lose");
        if (!ElevatorCalled) return;
        ElevatorTime -= Time.deltaTime;
        if (motor != null) motor.transform.position = Map.lift.position;
        float t = Mathf.Clamp01(1 - ElevatorTime / ElevatorWait);
        Map.lift.position = liftHome + Vector3.up * 13.5f * (1 - t);
        if (ElevatorTime > 0) return;
        if (!Boarding)
        {
            Boarding = true;
            Director.Say("Kafese gir!");
            Talk.Scene("binis");
            Sfx.Play("door_open", Map.lift.position, 1, 60, 0.85f, 3);
            Sfx.LoopLevel(motor, 0.3f);
        }
        int inside = 0, need = 0;
        foreach (var s in Survivor.All)
        {
            if (!s.Alive) continue;
            Vector3 d = s.Position - Map.lift.position;
            bool on = Mathf.Abs(d.x) < 1.5f && Mathf.Abs(d.z) < 1.5f && d.y > -0.5f && d.y < 2;
            if (s.life == Life.Up) need++;
            if (on && s.life == Life.Up) inside++;
        }
        bool me = Player.Alive && Vector3.Distance(Player.Position, Map.lift.position) < 2.1f;
        board = inside > 0 && (inside >= need || me) ? board + Time.deltaTime : 0;
        if (board > (inside >= need ? 1.5f : 9f)) End(GameState.Won, "win");
    }
}
