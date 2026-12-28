using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using UnityEngine;
namespace SandBarons
{
    public static class L { public static bool El; public static string T(string en, string el) => El ? el : en; }
    public static class Proto { public const int Version = 9; }
    enum Msg : byte { Hello, World, WorldEnd, Reject, Stat, Tiles, BAdd, BDel, BState, Belts, Worms, Players, Event, Move, Dig, Dump, Build, Remove, Buy, Take, Bye, Cars, Board, Ride, BuyCar, SellCar, Repair, Rename, Look, Track, Trains, Rates, Filter, Link, Hatch, LoseEgg, Bots, Job, Wake, Clean, Stow, Sleep, Talk, Hurt, Again, Beasts, Light, Reroute, Beast, Mis, Answer, Sign, Pull, Voice }

    /// <summary>Boot, menu state, single player and online play. The host runs the rules; the others show what it sends.</summary>
    public partial class Game : MonoBehaviour
    {
        public static Game I; public World world; public readonly Garage garage = new Garage(); public Views views; public Ground ground; public Env env; public PlayerCtl ctl; public Hud hud; public Sfx sfx; public Voice voice; public Camera cam; public bool playing, paused; public int myId = 1; public string myName = "Baron"; public int myLook = 0;
        public ITransport net; public bool IsHost => net == null || net.IsHost; public bool InMenu => !playing; public Player Me => world != null && world.players.TryGetValue(myId, out var p) ? p : null; public string status = ""; float acc, saveT; int slot; public Tutorial tutor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (I) return; var g = new GameObject("Game"); DontDestroyOnLoad(g); g.AddComponent<Game>(); }
        void Awake()
        {
            I = this; Application.runInBackground = true; myLook = PlayerPrefs.GetInt("look", 0); L.El = PlayerPrefs.GetInt("lang", Application.systemLanguage == SystemLanguage.Greek ? 1 : 0) == 1; PlayerCtl.Sens = PlayerPrefs.GetFloat("sens", 1.8f); Pad.Sens = PlayerPrefs.GetFloat("padsens", 1); AudioListener.volume = PlayerPrefs.GetFloat("vol", .8f); PostFx.quality = PlayerPrefs.GetInt("quality", 2); AutoTest.Check(gameObject); PostFx.Apply();
            var c = new GameObject("Camera"); c.tag = "MainCamera"; cam = c.AddComponent<Camera>(); cam.fieldOfView = PlayerPrefs.GetFloat("fov", 72); cam.nearClipPlane = .05f; cam.farClipPlane = 3500; cam.allowHDR = true; cam.allowMSAA = true; c.AddComponent<AudioListener>(); c.AddComponent<PostFx>();
            env = gameObject.AddComponent<Env>(); ground = new GameObject("Ground").AddComponent<Ground>(); views = new GameObject("Views").AddComponent<Views>(); ctl = gameObject.AddComponent<PlayerCtl>(); ctl.cam = cam; sfx = gameObject.AddComponent<Sfx>(); voice = gameObject.AddComponent<Voice>(); hud = gameObject.AddComponent<Hud>();
            SteamService.Init(); if (SteamService.Ready) myName = SteamService.Name; else myName = PlayerPrefs.GetString("name", Environment.UserName); SteamService.OnJoinHost = id => { if (!playing) Join(SteamTransport.Connect(id)); }; SteamService.CheckLaunchInvite(); Updater.Begin(this); Backdrop();
        }
        void Backdrop() { var w = new World(); w.New(7); w.earned = 1 << 20; w.money = 1 << 20; w.time = Rules.DayLength * .40f; w.stormIn = 1e9f; w.wildIn = 1e9f; Demo(w); Show(w); hud?.Portrait(false); cam.transform.SetPositionAndRotation(new Vector3(-17, w.f.Height(-17, -9) + 3.0f, -9), Quaternion.Euler(3, 15, 0)); }
        /// <summary>A small working factory for the menu picture and the tests.</summary>
        public static void Demo(World w)
        {
            void Line(int x, int z, int r, int n) { for (int i = 0; i < n; i++) w.Build(BKind.Belt, x + World.DX(r) * i, z + World.DZ(r) * i, r); }
            w.Build(BKind.Digger, -18, 7, 1); w.Build(BKind.Digger, -18, 1, 1); Line(-15, 8, 1, 3); Line(-15, 2, 1, 1); Line(-14, 2, 0, 6); Line(-12, 8, 1, 10); w.Build(BKind.Silo, -9, 11, 2); w.Build(BKind.Hopper, 6, 7, 3); Line(5, 8, 3, 2); w.Build(BKind.Solar, -13, 12, 0); w.Build(BKind.Solar, -16, 12, 0); w.Build(BKind.Turbine, -20, 14, 0); w.Build(BKind.Blower, -7, 15, 2); w.Build(BKind.Wall, -23, 2, 1); w.Build(BKind.Wall, -23, 6, 1); for (int i = 0; i < 5; i++) { w.Build(BKind.Tree, -22 + i * 2, -3 - i % 2, 0); w.list[w.list.Count - 1].work = .5f + .1f * i; } w.Build(BKind.DronePort, 11, 1, 0); w.Build(BKind.Outpost, 13, 6, 3); w.ev.Clear();
        }
        void Show(World w) { world = w; ground.Build(w.f); env.Build(w.f.Seed, w.f.Gen); env.Now(w, w.storm > 0 ? 1 : 0); views.Begin(w); w.Roomy = views.Room; }

        // ---------------- start and stop
        static string SavePath(int s) => Path.Combine(Application.persistentDataPath, $"desert{s}.sav"); public static bool HasSave(int s) => File.Exists(SavePath(s));
        public void Play(int s, bool fresh, ITransport t)
        {
            slot = s; var w = new World(); bool ok = false; if (!fresh && HasSave(s)) { try { using var f = File.OpenRead(SavePath(s)); using var z = new DeflateStream(f, CompressionMode.Decompress); using var r = new BinaryReader(z); ok = w.Read(r); } catch (Exception e) { Debug.LogWarning("save: " + e.Message); try { File.Copy(SavePath(s), SavePath(s) + ".bad", true); } catch { } } }
            if (!ok) { w = new World(); w.New(AutoTest.Running ? 3 : UnityEngine.Random.Range(1, 100000)); } net = t; myId = 1; Open(w);
        }
        /// <summary>For the self-test: back into a world that is already there.</summary>
        public void Resume(World w) { Show(w); playing = true; ctl.Spawn(myId); hud.Begin(); }
        public void Lesson() { net = null; myId = 1; slot = -1; Open(Tutorial.Desert()); tutor = new Tutorial(); ctl.pos = new Vector3(-9, world.f.Height(-9, 6), 6); ctl.yaw = 315; ctl.pitch = 8; }
        void Open(World w) { tutor?.End(); tutor = null; w.players.Clear(); w.players[myId] = new Player { id = myId, name = myName, look = myLook }; Show(w); playing = true; paused = false; ctl.Spawn(myId); saveT = 0; Income.Reset(); hud.Begin(); }
        public void HostSteam(int s, bool fresh) { SteamService.CreateLobby(Rules.MaxPlayers); Play(s, fresh, SteamTransport.Host()); }
        public void HostLan(int s, bool fresh) { try { Play(s, fresh, UdpTransport.Host(UdpTransport.DefaultPort)); } catch (Exception e) { status = e.Message; } }
        public void Join(ITransport t) { net = t; joining = true; status = L.T("Connecting...", "Σύνδεση..."); inbox.SetLength(0); }
        public bool joining;
        public void Save()
        {
            if (!IsHost || world == null || slot < 0 || AutoTest.Running) return; try { string p = SavePath(slot); using (var f = File.Create(p + ".new")) using (var z = new DeflateStream(f, System.IO.Compression.CompressionLevel.Fastest)) using (var o = new BinaryWriter(z)) world.Write(o); if (File.Exists(p)) File.Delete(p); File.Move(p + ".new", p); } catch (Exception e) { Debug.LogWarning("save: " + e.Message); }
        }
        public void Leave(string why = "") { Env.Under = false; voice.Forget(); tutor?.End(); tutor = null; if (playing) Save(); CloseNet(); SteamService.LeaveLobby(); joining = false; playing = false; paused = false; status = why; ctl.Cancel(); Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Backdrop(); }
        void OnApplicationQuit() { if (playing) Save(); CloseNet(); SteamService.Shutdown(); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f); Pad.Menu = !playing || hud.MenuOpen; Pad.Car = playing && Me != null && (Me.veh != 0 || Me.ride != 0); Pad.Calling = playing && world != null && world.misOn == 1; SteamService.Tick(); NetPoll(); if (world == null) return;
            if (IsHost) { bool stop = paused && net == null; if (!stop) { acc += dt; while (acc >= .05f) { acc -= .05f; world.Tick(.05f); } } views.beltFrac = Mathf.Clamp01((float)(world.BeltPhase + acc) / Rules.BeltStep); if (playing) { saveT += dt; if (saveT > 60) { saveT = 0; Save(); } } }
            else views.beltFrac = Mathf.Clamp01((Time.time - beltAt) / Rules.BeltStep);
            if (!(paused && net == null)) garage.Tick(dt); if (playing) { bool lok = !hud.MenuOpen && !AutoTest.Running; if (!IsHost) world.time += dt; Cursor.lockState = lok ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !lok; ctl.Tick(dt, lok); } else if (!AutoTest.Running) { float t = Time.time * .03f; cam.transform.rotation = Quaternion.Euler(4 + Mathf.Sin(t * 1.7f), 15 + Mathf.Sin(t) * 6, 0); }
            env.Tick(world, dt); ground.Tick(cam.transform.position); tutor?.Tick(dt); views.Tick(dt, cam.transform.position, playing ? myId : 0); sfx.Tick(world, cam.transform.position); if (playing) { Income.Tick(world, dt); Goals.Tick(world, dt); } if (IsHost) { foreach (var e in world.ev) { if (playing) OnEvent(e); if (net != null) SendEvent(e); } world.ev.Clear(); if (net != null) HostSend(dt); }
        }

        float bottomT; bool hitBottom; float builtT; public void OnEvent(Ev e)
        {
            var p = new Vector3(e.x, e.y, e.z); switch (e.k)
            {
                case EvKind.Dug: if (e.a == myId && tutor == null) Goals.Add("spoon", e.b); break; case EvKind.Sold: sfx.At("cash", p, .8f); if (e.a == myId) hud.Pop("+$" + Hud.N(e.b), 0); break; case EvKind.Dumped: sfx.At("pour", p, 1); break;
                case EvKind.Built: { bool small = e.b == (int)BKind.Belt; if (!small || Time.time - builtT > .05f) sfx.At("build", p, small ? .6f : .9f); builtT = Time.time; views.Puff(p, small ? .6f : 1.2f, small ? 2 : 6, .4f); break; } case EvKind.Turned: sfx.At("click", p, .7f); break; case EvKind.Removed: sfx.At("remove", p, .9f); views.Puff(p, 1.2f, 8, .5f); break;
                case EvKind.Found: { if (!IsHost) world.finds[e.a].taken = true; sfx.At("find", p, 1); int v = world.finds[e.a].value; if (e.b == 3) break; if (e.b == 5) { hud.Pop(L.T("A sandworm egg", "Αυγό σκουληκιού"), 1); var ca = world.CaveAt(e.x, e.z); if (World.Below(ctl.pos.y) && ca == world.CaveAt(ctl.pos.x, ctl.pos.z)) ctl.Shake(e.a); break; } if (e.b == 6) { int have = world.pieces + (IsHost ? 0 : 1); hud.Pop(L.T("A piece of a treasure map: ", "Κομμάτι από χάρτη θησαυρού: ") + ((have - 1) % World.PerMap + 1) + " / " + World.PerMap, 1); break; } if (e.b == 7) { hud.Pop(L.T("The golden mask! Everything sells 5% higher", "Η χρυσή μάσκα! Όλα πουλιούνται 5% ακριβότερα") + "  +$" + Hud.N((long)(v * world.Deal)), 1); sfx.Play("rank", 1); if (World.Below(ctl.pos.y) && world.CaveAt(e.x, e.z) == world.CaveAt(ctl.pos.x, ctl.pos.z)) ctl.Shake(e.a); break; } hud.Pop(e.b == 2 ? L.T("Relic found: everything sells 3% higher", "Βρέθηκε κειμήλιο: όλα πουλιούνται 3% ακριβότερα") : (e.b == 1 ? L.T("Buried crate", "Θαμμένο κιβώτιο") : e.b == 4 ? L.T("Cave crystal", "Κρύσταλλος της σπηλιάς") : L.T("Desert crystal", "Κρύσταλλος της ερήμου")) + "  +$" + Hud.N((long)(v * world.Deal)), 1); break; }
                case EvKind.Upgraded: sfx.Play("up", .9f); hud.Pop(L.T(Rules.UpEn[e.a], Rules.UpEl[e.a]) + (e.a == 0 ? ": " + L.T(Rules.ToolEn[e.b], Rules.ToolEl[e.b]) : "  " + (e.b + (e.a == 1 ? 1 : 0))), 1); break;
                case EvKind.Licence: sfx.Play("rank", 1); hud.Rank(e.a); break; case EvKind.WormCalled: sfx.Play("rumble", 1); hud.Pop(L.T("Something big is coming through the sand...", "Κάτι μεγάλο έρχεται μέσα από την άμμο..."), 2); break;
                case EvKind.WormTamed: sfx.At("roar", p, 1); hud.Pop(L.T("A sandworm now works for you", "Ένα σκουλήκι δουλεύει πια για σένα"), 1); break; case EvKind.WormBurst: sfx.At("burst", p, 1); for (int i = 0; i < 3; i++) views.Puff(p, 3.6f, 8, 2.6f); break;
                case EvKind.StormWarn: if (e.b == 1) { sfx.Play("siren", 1); sfx.Play("rumble", .8f); hud.Pop(L.T("A GIANT STORM is coming from the south-west. Two minutes: walls, blowers, and everybody into the tent!", "ΓΙΓΑΝΤΟΘΥΕΛΛΑ από νοτιοδυτικά. Δύο λεπτά: τοίχοι, φυσητήρες, και όλοι στη σκηνή!"), 2); break; } sfx.Play("siren", .5f); hud.Pop(L.T("Sandstorm in 25 seconds. Into the tent, or behind a wall!", "Αμμοθύελλα σε 25 δευτερόλεπτα. Στη σκηνή ή πίσω από τοίχο!"), 2); break; case EvKind.StormStart: if (e.b == 1) { sfx.Play("thunder", 1); sfx.Play("rumble", 1); hud.Pop(L.T("The giant storm is here!", "Ήρθε η γιγαντοθύελλα!"), 2); break; } sfx.Play("thunder", .8f); hud.Pop(L.T("The storm is here. It fills machines and brings sand back", "Ήρθε η θύελλα. Γεμίζει τις μηχανές και φέρνει πίσω άμμο"), 2); break; case EvKind.StormEnd: Goals.Add("storm"); hud.Pop(L.T("The storm has passed. Sweep the machines clean with E", "Πέρασε η θύελλα. Καθάρισε τις μηχανές με E"), 0); break;
                case EvKind.Bought: sfx.At("cash", p, .9f); views.Puff(p, 1.6f, 8, .5f); break; case EvKind.Broken: sfx.At("clang", p, 1); views.Puff(p, 3f, 14, 2f); hud.Pop(e.b == 2 ? L.T("The blast broke a machine: repair it with E", "Η έκρηξη χάλασε μια μηχανή: φτιάξ' την με E") : e.b == 1 ? L.T("The storm broke a machine: repair it with E", "Η θύελλα χάλασε μια μηχανή: φτιάξ' την με E") : L.T("A wild worm broke a machine: repair it with E", "Άγριο σκουλήκι χάλασε μια μηχανή: φτιάξ' την με E"), 2); break; case EvKind.Repaired: sfx.At("clang", p, 1); hud.Pop(L.T("Repaired", "Φτιάχτηκε"), 0); break;
                case EvKind.WildComing: sfx.At("roar", p, 1); sfx.Play("rumble", .8f); hud.Pop(L.T("A wild sandworm is heading for the base! Hit it, or build sonic towers", "Άγριο σκουλήκι έρχεται στη βάση! Χτύπα το, ή χτίσε ηχητικούς πύργους"), 2); break; case EvKind.WildGone: if (e.b == 2) Goals.Add("wild"); sfx.At("roar", p, .8f); if (e.b == 1) sfx.At("sonic", p, 1); hud.Pop(e.b == 2 ? L.T("You drove the worm away! ", "Το έδιωξες! ") + "+$" + Hud.N((long)(1500 * world.Deal)) : e.b == 1 ? L.T("The sonic tower turned the worm away", "Ο ηχητικός πύργος έδιωξε το σκουλήκι") : L.T("The wild worm is gone", "Το άγριο σκουλήκι έφυγε"), e.b == 0 ? 2 : 1); break;
                case EvKind.WormGrew: { sfx.At("roar", p, .8f); var wo = world.worms.Find(o => o.id == e.a); hud.Pop((wo?.name ?? "") + L.T(" has grown to level ", ": μεγάλωσε, επίπεδο ") + e.b, 1); break; } case EvKind.Spill: views.Puff(p, .8f, 1, .5f); break;
                case EvKind.LastWind: if (e.a == 0) { sfx.Play("thunder", 1); sfx.Play("rumble", 1); hud.Pop(L.T("The last wind is blowing...", "Φυσάει ο τελευταίος άνεμος..."), 1); } else { if (!IsHost) world.finds.Add(new Find { kind = FindKind.Grain, x = e.x, y = e.y + .02f, z = e.z }); sfx.Play("find", 1); hud.Pop(L.T("One grain of sand is left. It shines near the trade pad", "Έμεινε ένας κόκκος άμμου. Λάμπει κοντά στην πίστα εμπορίου"), 1); } break;
                case EvKind.Linked: sfx.At("build", p, 1); sfx.Play("rank", .6f); hud.Pop(L.T("The rails are laid", "Στρώθηκαν οι ράγες") + "  -$" + Hud.N(e.b), 1); break; case EvKind.Departed: sfx.At("horn", p, .55f); break; case EvKind.Arrived: sfx.At("clang", p, .5f); break;
                case EvKind.Hatched: sfx.At("roar", p, .7f); views.Puff(p, 2.5f, 12, 1.5f); Goals.Add("hatch"); { var wo = world.worms.Find(o => o.id == e.a); hud.Pop(L.T("The egg hatched: ", "Το αυγό εκκολάφθηκε: ") + (wo?.name ?? L.T("a small worm", "ένα σκουληκάκι")), 1); } break; case EvKind.LostEgg: if (!IsHost) world.finds[e.a].taken = false; break;
                case EvKind.Shot: views.Fire(e.a, p); { var gn = world.byId.TryGetValue(e.a, out var q) ? q : null; if (gn != null) sfx.At(gn.kind == BKind.Cannon ? "burst" : "clang", new Vector3(gn.CX, gn.y + 2, gn.CZ), gn.kind == BKind.Cannon ? .9f : .45f); } break;
                case EvKind.MotherComes: views.Beat(); sfx.Play("rumble", 1); hud.Pop(L.T("The ground shakes. The mother of the worms is coming!", "Τρέμει η γη. Έρχεται η μάνα των σκουληκιών!"), 2); break; case EvKind.MotherCalls: sfx.Play("roar", 1); hud.Pop(L.T("She calls her children!", "Φωνάζει τα παιδιά της!"), 2); break;
                case EvKind.MotherGone: sfx.At("roar", p, 1); hud.Pop(L.T("The mother has gone back under the sand. Repair, and build more guns", "Η μάνα χάθηκε κάτω από την άμμο. Επισκεύασε και χτίσε κι άλλα όπλα"), 2); break;
                case EvKind.MotherBeaten: sfx.At("roar", p, 1); sfx.Play("rank", 1); for (int i = 0; i < 8; i++) views.Puff(p + UnityEngine.Random.insideUnitSphere * 8, 6, 8, 3); Goals.Add("mother"); hud.Pop(L.T("The mother is beaten! No wild worm will come again", "Νίκησες τη μάνα! Άγριο σκουλήκι δεν ξανάρχεται"), 1); hud.Pop("+$" + Hud.N(e.b), 0); break;
                case EvKind.Cleaned: sfx.At("pour", p, .7f); views.Puff(p + Vector3.up, 1.6f, 9, .8f); break;
                case EvKind.Bottom: if (e.a == myId && Time.time - bottomT > .35f) { bottomT = Time.time; sfx.Play("clang", .45f); views.Sparks(p + Vector3.up * .05f); if (tutor == null) { if (!hitBottom) hud.Pop(L.T("You hit the floor of the desert. No tool goes deeper", "Χτύπησες τον πάτο της ερήμου. Κανένα εργαλείο δεν πάει πιο κάτω"), 1); hitBottom = true; } } break;
                case EvKind.Uncovered: hud.Pop(L.T("The storm has blown something free. It shines: look at the map", "Η θύελλα ξέθαψε κάτι. Λάμπει: κοίτα τον χάρτη"), 1); hud.free = e.a; break;
                case EvKind.TombFound: sfx.Play("rank", 1); hud.Pop(L.T("The map is complete! A red X on your map shows an old tomb", "Ο χάρτης συμπληρώθηκε! Ένα κόκκινο X στον χάρτη σου δείχνει έναν παλιό τάφο"), 1); break;
                case EvKind.Folk: sfx.Play("up", .8f); hud.Pop(e.b == 1 ? L.T("Somebody has moved into a house you dug free!", "Κάποιος ήρθε να μείνει σε σπίτι που ξέθαψες!") : L.T("One more house has people again: ", "Άλλο ένα σπίτι έχει ξανά κόσμο: ") + e.b, 1); break;
                case EvKind.JobNew: sfx.Play("find", .7f); hud.Pop(L.T("Someone in the old city waves to you: he has a job", "Κάποιος στην παλιά πόλη σου κάνει νόημα: έχει δουλειά"), 1); break; case EvKind.JobTaken: sfx.Play("click", .8f); hud.Pop(Hud.JobText(world, e.a), 1); break; case EvKind.JobDone: sfx.At("cash", p, 1); sfx.Play("up", .8f); hud.Pop(L.T("Job done! ", "Η δουλειά έγινε! ") + "+$" + Hud.N(e.b), 1); break;
                case EvKind.Slept: if (e.a == 0) { Me.sleep = false; hud.Pop(L.T("Good morning", "Καλημέρα"), 0); } break; case EvKind.ChestSold: sfx.Play("cash", 1); hud.Pop(L.T("The chest sold at sunrise: ", "Το σεντούκι πούλησε με την ανατολή: ") + "+$" + Hud.N(e.b), 0); break;
                case EvKind.Land: sfx.Play("rank", 1); hud.Pop(L.T(Rules.RegionEn[e.a], Rules.RegionEl[e.a]) + L.T(": emptied! All sand sells 5% higher", ": άδειασε! Όλη η άμμος πουλιέται 5% ακριβότερα") + "   +$" + Hud.N(e.b), 1); break;
                case EvKind.Lit: sfx.At("click", p, 1); hud.Pop(L.T("The fuse is burning. Get away!", "Άναψε το φιτίλι. Απομακρύνσου!"), 2); break;
                case EvKind.Boom: views.Blow(p); sfx.At("burst", p, 1); sfx.At("thunder", p, 1); Goals.Add("boom"); { float d = Vector3.Distance(p, ctl.pos); ctl.Shake(d * .5f); if (d < 10 && Me != null && Me.veh == 0 && Me.ride == 0) ctl.Throw(p, 1 - d / 10); } break;
                case EvKind.Stung: sfx.At("no", p, 1); if (e.a == myId) { ctl.Shake(3f); hud.Pop(e.b > 0 ? L.T("A scorpion stung you: you spilled ", "Σε τσίμπησε σκορπιός: σου χύθηκαν ") + e.b + L.T(" sand", " άμμος") : L.T("A scorpion stung you! Hit it with your tool", "Σε τσίμπησε σκορπιός! Χτύπα τον με το εργαλείο σου"), 2); } break;
                case EvKind.BeastHit: sfx.At("thump", p, 1); views.Puff(p + Vector3.up * .3f, .7f, 4, .5f); break;
                case EvKind.BeastGone: if (e.a == (int)BeastKind.Bandit) { Goals.Add("bandit"); hud.Pop(L.T("A bandit dropped his sack and ran! ", "Ένας ληστής παράτησε το σακί και το έσκασε! ") + "+$" + Hud.N(e.b), 1); } else hud.Pop(L.T("The scorpion is gone. ", "Πάει ο σκορπιός. ") + "+$" + Hud.N(e.b), 0); break;
                case EvKind.Tamed: sfx.Play("up", .8f); Goals.Add("camel"); hud.Pop(L.T("The camel follows you now. E gives it your sand", "Η καμήλα σε ακολουθεί πια. Με E της δίνεις την άμμο σου"), 1); break;
                case EvKind.CamelSold: sfx.At("cash", p, .9f); hud.Pop(L.T("The camel sold its load: ", "Η καμήλα πούλησε το φορτίο της: ") + "+$" + Hud.N(e.b), 0); break;
                case EvKind.BanditsCome: sfx.Play("horn", .7f); hud.Pop(e.a + L.T(" bandits are coming for your sand! Lamps and harpoon towers stop them, and so does your spade", " ληστές έρχονται για την άμμο σου! Τους σταματούν προβολείς, πύργοι με καμάκι και το φτυάρι σου"), 2); break;
                case EvKind.Robbed: sfx.Play("no", .7f); hud.Pop(L.T("A bandit got away with ", "Ένας ληστής ξέφυγε με ") + e.a + L.T(" loads", " φορτία"), 2); break;
                case EvKind.MisNew: sfx.Play("siren", .35f); sfx.Play("click", 1); hud.Pop(L.T("Radio: ", "Ασύρματος: ") + Hud.CallText(e.a), 1); break; case EvKind.MisOn: sfx.Play("up", .7f); break;
                case EvKind.MisGot: sfx.At("find", p, 1); if (e.a == World.MLost) hud.Pop(L.T("Found! Take him to your tent, on foot or by car", "Τον βρήκες! Πήγαινέ τον στη σκηνή σου, με τα πόδια ή με όχημα"), 1); break; case EvKind.MisDone: sfx.Play("rank", .9f); sfx.Play("cash", .8f); Goals.Add("radio"); hud.Pop(L.T("They are saved! ", "Σώθηκαν! ") + "+$" + Hud.N(e.b), 1); break; case EvKind.MisFail: sfx.Play("no", .8f); hud.Pop(L.T("Too late. Somebody else had to help", "Άργησες. Βοήθησε κάποιος άλλος"), 2); break;
                case EvKind.Emote: views.Emote(e.a, e.b); if (e.a != myId && world.players.TryGetValue(e.a, out var who) && Vector3.Distance(p, ctl.pos) < 60) hud.Pop(who.name + ": " + Hud.SignText(e.b), 0); break; case EvKind.Ping: hud.Mark(e.a, e.b, p); sfx.Play("find", .5f); break;
                case EvKind.Pulled: { var from = p + Vector3.up * 1.1f; if (world.players.TryGetValue(e.a, out var q2)) views.Rope(1 + e.a, from, new Vector3(q2.x, q2.y + 1.2f, q2.z)); if (e.a == myId) ctl.Tug(p); break; }
                case EvKind.End: world.ending = 3; sfx.Play("rank", 1); hud.Ending(); break;
                case EvKind.Denied: if (e.a > 0) hud.Deny(e.a); break;
            }
        }
        public void Use(Building b)
        {
            if (b.kind == BKind.Filter) { hud.PickItem(b.id); return; } if (b.kind == BKind.Charge) { AskLight(b.id); return; } if (b.kind == BKind.Pump) { AskReroute(b.id); return; } if (b.kind == BKind.RobotHub) { hud.PickJob(b.id); return; } if (b.kind == BKind.Drum) { if (b.fed >= Rules.DrumFeed && world.Boss == null) AskWake(b.id); return; } if (b.kind == BKind.Station) { if (world.TrackOf(b.id) == null) AskLink(b.id); return; } if (b.kind == BKind.WormDock) { if (world.eggs > 0 && !world.worms.Exists(q => q.dock == b.id && !q.wild)) AskHatch(b.id); return; }
            bool takes = b.kind == BKind.TradePad || b.kind == BKind.Hopper || b.kind == BKind.Silo; if (!takes) return; if (Me.sand <= 0) { hud.Pop(L.T("Your pack is empty", "Το σακίδιό σου είναι άδειο"), 2); return; }
            if (b.kind != BKind.TradePad && Me.sand < 10) { hud.Pop(L.T("At least 10 sand are needed", "Χρειάζονται τουλάχιστον 10 άμμος"), 2); return; } if (b.kind != BKind.TradePad && world.Room(b, Item.Sand) < 1) { hud.Pop(L.T("It is full", "Είναι γεμάτο"), 2); return; } AskDump(b.id);
        }
    }
}
