#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu: Tools > Survival Horror Demo > Build Blockout Map
// Generates the full demo level in the current scene using primitives.
// Open a NEW EMPTY SCENE before running this.
namespace SurvivalHorrorDemo
{
    public static class SurvivalHorrorDemoBuilder
    {
        // ── Constants ───────────────────────────────────────────────────────
        const float WT = 0.25f;   // wall thickness
        const float DW = 1.5f;    // standard door width
        const float DH = 2.4f;    // standard door height
        static readonly float NaN = float.NaN;

        // ── Colors ──────────────────────────────────────────────────────────
        static Color CF  = new Color(0.18f, 0.17f, 0.15f);   // floor
        static Color CC  = new Color(0.12f, 0.12f, 0.12f);   // ceiling
        static Color CW  = new Color(0.28f, 0.26f, 0.24f);   // wall default
        static Color CWG = new Color(0.22f, 0.26f, 0.20f);   // gas room wall
        static Color CWS = new Color(0.20f, 0.22f, 0.27f);   // security room wall
        static Color CWF = new Color(0.16f, 0.15f, 0.14f);   // final room wall (darker)
        static Color CD  = new Color(0.38f, 0.33f, 0.28f);   // door
        static Color CKP = new Color(0.10f, 0.18f, 0.48f);   // keypad
        static Color CFB = new Color(0.12f, 0.12f, 0.12f);   // fuse box
        static Color CV  = new Color(0.60f, 0.10f, 0.10f);   // valve
        static Color CGM = new Color(0.30f, 0.72f, 0.30f);   // gas mask pickup
        static Color CFU = new Color(0.90f, 0.80f, 0.10f);   // fuse pickup
        static Color CGN = new Color(0.15f, 0.15f, 0.15f);   // pistol
        static Color CAM = new Color(0.70f, 0.60f, 0.10f);   // ammo
        static Color CRD = new Color(0.20f, 0.50f, 0.80f);   // radio
        static Color CZO = new Color(0.38f, 0.42f, 0.32f);   // zombie
        static Color CRU = new Color(0.72f, 0.18f, 0.10f);   // rusher
        static Color CBR = new Color(0.44f, 0.34f, 0.20f);   // barricade/body
        static Color CPT = new Color(0.52f, 0.44f, 0.30f);   // portrait
        static Color CKC = new Color(0.10f, 0.40f, 0.12f);   // keycard reader

        // ── Cross-room references (set during build, wired at end) ──────────
        static SimpleDoor     _doorGasExit;
        static SimpleDoor     _doorSecurityEntry;
        static SimpleDoor     _doorSecurityExit;
        static SimpleDoor     _doorFinalEntry;
        static GasValve[]     _gasValves = new GasValve[3];
        static ToxicGasVolume _gasVolume;
        static FuseBoxReceiver _fuseBox;

        // ── Entry point ─────────────────────────────────────────────────────

        // ── Quick fix for existing scenes: sets Door_FuseToSecurity to Slide mode ──
        [MenuItem("Tools/Survival Horror Demo/Fix Fuse Door (existing scene)")]
        static void FixFuseDoor()
        {
            SimpleDoor[] allDoors = Object.FindObjectsByType<SimpleDoor>(FindObjectsSortMode.None);
            SimpleDoor target = null;
            foreach (var d in allDoors)
                if (d.gameObject.name == "Door_FuseToSecurity") { target = d; break; }

            if (target == null)
            {
                EditorUtility.DisplayDialog("Not found",
                    "Could not find 'Door_FuseToSecurity' in this scene.\nRebuild the map first.",
                    "OK");
                return;
            }

            Undo.RecordObject(target, "Fix Fuse Door");
            target.moveType          = SimpleDoor.MoveType.Slide;
            // Pocket-slide north (+Z) into the wall section at z=27.75–31.
            // Fully clears the doorway (z=26.25–27.75) without ceiling conflicts.
            target.slideOffset       = new Vector3(0f, 0f, 3.0f);
            target.slideSpeed        = 4f;
            target.interactionMode   = SimpleDoor.InteractionMode.LockedOnly;
            target.autoPivotSide     = SimpleDoor.AutoPivotSide.None;
            EditorUtility.SetDirty(target);

            EditorUtility.DisplayDialog("Fixed!",
                "Door_FuseToSecurity is now set to Slide mode.\nSave the scene (Ctrl+S) to keep this fix.",
                "OK");
        }

        // Names of every ROOT object the builder creates. Used to wipe a previous
        // build so running this twice never stacks duplicate levels on top of each other.
        static readonly string[] DemoRootNames =
        {
            "SimpleTextUI", "GameMenu", "InGameMessageUI", "GasMaskOverlayCanvas", "Player", "Moonlight",
            "Level_StartRoom", "Level_SecretSupply", "Level_GasRoom", "Level_FuseSector",
            "Level_SecurityRoom", "Level_FinalRoom", "Level_VentEscape",
            "Level_DarkMaze", "Level_SpitterGallery",
            "Level_SupplyRoom", "Level_JetpackSection",
        };

        // Deletes every previously-built demo object from the active scene.
        // Matches by exact root name, so it catches ALL duplicates (even identical names).
        static int ClearDemo()
        {
            int removed = 0;
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                bool isDemo = System.Array.IndexOf(DemoRootNames, root.name) >= 0
                           || root.name.StartsWith("Level_")
                           || root.name.EndsWith("_AutoPivot"); // runtime pivots from SimpleDoor
                if (isDemo)
                {
                    Undo.DestroyObjectImmediate(root);
                    removed++;
                }
            }
            // Safety sweep: nuke any stray duplicate player rigs / UI left behind.
            foreach (var inv in Object.FindObjectsByType<PlayerInventory>(FindObjectsSortMode.None))
                if (inv != null) { Undo.DestroyObjectImmediate(inv.gameObject); removed++; }
            foreach (var ui in Object.FindObjectsByType<SimpleTextUI>(FindObjectsSortMode.None))
                if (ui != null) { Undo.DestroyObjectImmediate(ui.gameObject); removed++; }

            return removed;
        }

        [MenuItem("Tools/Survival Horror Demo/Clear Demo Level")]
        static void ClearDemoMenu()
        {
            int n = ClearDemo();
            EditorUtility.DisplayDialog("Clear Demo Level",
                n == 0 ? "No demo objects found in this scene."
                       : $"Removed {n} demo object(s). The scene is now clean.",
                "OK");
        }

        [MenuItem("Tools/Survival Horror Demo/Build Blockout Map")]
        static void Build()
        {
            if (!EditorUtility.DisplayDialog("Build Blockout Map",
                "This will CLEAR any existing demo level in the current scene, then build a fresh one.\n\n" +
                "(Running this multiple times is now safe — it will not stack duplicates.)",
                "Build", "Cancel")) return;

            int grp = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build SurvivalHorror Map");

            // Wipe any previous build first so we never stack duplicate levels.
            int cleared = ClearDemo();
            if (cleared > 0) Debug.Log($"[DemoBuilder] Cleared {cleared} object(s) from a previous build.");

            // UI singleton
            var uiGO = Spawn("SimpleTextUI");
            uiGO.AddComponent<SimpleTextUI>();

            // Start / pause / game-over menus
            var menuGO = Spawn("GameMenu");
            menuGO.AddComponent<GameMenuManager>();

            // In-game subtitle line (bottom-center). SimpleTextUI routes its messages here.
            var msgGO = Spawn("InGameMessageUI");
            msgGO.AddComponent<InGameMessageUI>();

            // Build each section
            BuildStartRoom();
            BuildSecretSupplyRoom();
            BuildGasRoom();
            BuildFuseSector();
            BuildSecurityRoom();
            BuildFinalCombatRoom();
            BuildVentEscape();
            BuildDarkMaze();
            BuildSpitterGallery();
            BuildSupplyRoom();
            BuildJetpackSection();
            BuildPlayer();
            SetSceneAmbience();
            EnsureLight();

            // Wire cross-room references
            WireReferences();

            Undo.CollapseUndoOperations(grp);

            EditorUtility.DisplayDialog("Done!",
                "Map created (1 clean copy — any previous build was cleared).\n\n" +
                "CONTROLS:\n" +
                "WASD = Move  |  Mouse = Look  |  Shift = Sprint  |  C = Crouch\n" +
                "E = Interact  |  G = Gas Mask  |  R = Radio\n" +
                "1 = Axe  |  2 = Pistol  |  LMB = Attack\n" +
                "Tab / I = Grid Inventory\n\n" +
                "Enemies use physics collision (Rigidbody) — no NavMesh bake needed.\n" +
                "Start door: enter code 0417 on the keypad and the door is removed.",
                "Got it!");
        }

        // ════════════════════════════════════════════════════════════════════
        // ROOM 1 — START ROOM   x[-4,4]  z[-3,3]  h=3
        // ════════════════════════════════════════════════════════════════════
        static void BuildStartRoom()
        {
            var P = Section("Level_StartRoom");
            var G = Child(P, "Geometry");

            float x1=-4, x2=4, z1=-3, z2=3, h=3f;

            Floor  (G, "StartRoom_Floor",   x1,x2,z1,z2);
            Ceiling(G, "StartRoom_Ceiling", x1,x2,z1,z2, h);

            // South wall  (no door)
            WallX(G,"StartRoom_Wall_S", z1, x1,x2, h, NaN, CW);
            // North wall  (keypad door at x=0)
            WallX(G,"StartRoom_Wall_N", z2, x1,x2, h, 0f, CW);
            // West wall   (secret keycard door at z=0 → secret supply room)
            WallZ(G,"StartRoom_Wall_W", x1, z1,z2, h, 0f, CW);
            // East wall   (no door)
            WallZ(G,"StartRoom_Wall_E", x2, z1,z2, h, NaN, CW);

            // ── Corridor 1 (open connection to gas room) ──
            var GC = Child(P, "Corridor1_Geometry");
            BuildCorridor(GC,"Corridor1", -1.25f,1.25f, z2,7f, h, CW);

            // ── Objects ──

            // Dead soldier
            var soldier = Capsule(P,"DeadSoldier_Placeholder",
                new Vector3(-1.5f, 0.4f, 0.3f), new Vector3(0.5f,0.9f,0.5f), CBR);
            soldier.transform.rotation = Quaternion.Euler(90,20,0);
            var insp = soldier.AddComponent<InspectableObject>();
            insp.prompt = "Inspect soldier";
            insp.inspectionText = "The soldier looks like he died from blood loss. His hands are locked around a torn field note. His gas mask is scratched, but still usable.";

            // Field note near soldier
            var note = SmallCube(P,"SoldierNote_Pickup",
                new Vector3(-1.9f, 0.15f, 0.6f), new Vector3(0.25f,0.04f,0.18f), new Color(0.85f,0.80f,0.65f));
            var noteC = note.AddComponent<NoteInteractable>();
            noteC.prompt = "Read field note";
            noteC.noteTitle = "FIELD NOTE — SECTOR B";
            noteC.noteBody =
                "The gas reached Sector B faster than command predicted. Anyone without a mask is already dead.\n\n" +
                "If you find this, take my mask. The emergency door code is linked to Dr. Varga's identification number.\n\n" +
                "The answer is watching from the wall.";

            // Gas mask pickup
            var gasMask = SmallCube(P,"GasMask_Pickup",
                new Vector3(-1.0f, 0.22f, 0.8f), Vector3.one * 0.28f, CGM);
            var pi = gasMask.AddComponent<PickupItem>();
            pi.itemKind = ItemKind.GasMask;
            pi.displayName = "Gas Mask";
            pi.pickupMessage = "You picked up an old military gas mask.";

            // ── Emil Varga portrait on the East wall — a BREAKABLE SECRET hiding a keycard.
            // Inspecting still shows the V-0417 keypad clue; break it (axe/pistol) to reveal
            // a Level-2 keycard that opens the secret supply room.
            var portraitRoot = Spawn("VargaPortraitRoot");
            portraitRoot.transform.SetParent(P);
            portraitRoot.transform.position = new Vector3(3.9f, 1.6f, 0.5f);
            var breakable = portraitRoot.AddComponent<BreakableSecretObject>();
            breakable.prompt        = "Examine portrait";
            breakable.maxHealth     = 30f;
            breakable.inspectMessage =
                "DR. EMIL VARGA\nCHIEF RESEARCHER\nIDENTIFICATION CODE: V-0417\n\n" +
                "The portrait does not sit flush against the wall.";
            breakable.damagedMessage = "The old frame cracks under the impact.";
            breakable.brokenMessage  = "The frame falls away. A keycard was hidden behind it.";

            // Portrait visual (thin cube, textured with the Varga painting). Carries the
            // collider the axe/pistol hit and the player inspects.
            var portraitVisual = Cube(portraitRoot.transform, "PortraitVisual",
                new Vector3(3.9f, 1.6f, 0.5f), new Vector3(0.06f, 1.0f, 0.78f), CPT);
            ApplyTexture(portraitVisual, "Assets/Art/Paintings/soviet_scientist_emil_varga_portrait.png");
            breakable.intactVisual = portraitVisual;

            // Hidden Level-2 keycard — inactive until the portrait breaks.
            var hiddenCard = SmallCube(portraitRoot.transform, "HiddenKeycardPickup",
                new Vector3(3.65f, 1.6f, 0.5f), new Vector3(0.1f, 0.18f, 0.28f),
                new Color(0.15f, 0.15f, 0.65f));
            var hcPi = hiddenCard.AddComponent<PickupItem>();
            hcPi.itemKind = ItemKind.KeycardLevel2;
            hcPi.displayName = "Security Keycard";
            hcPi.pickupMessage = "A Level-2 security keycard, hidden behind the portrait.";
            hiddenCard.SetActive(false);
            breakable.objectsToReveal = new[] { hiddenCard };

            // Keypad (beside north door frame)
            var keypad = SmallCube(P,"Keypad_StartDoor",
                new Vector3(1.0f, 1.15f, z2 - 0.05f),
                new Vector3(0.22f, 0.32f, WT * 0.8f), CKP);
            var kpd = keypad.AddComponent<KeypadDoor>();
            kpd.correctCode         = "0417";
            kpd.linkedDoorName      = "Door_StartToGas"; // runtime fallback if serialized ref is null
            kpd.destroyDoorOnUnlock = true;              // destroy instead of animate (always works)

            // Keypad door
            var door1 = Door(P,"Door_StartToGas",
                new Vector3(0f, DH*0.5f, z2), new Vector3(DW, DH, WT*1.5f), CD);
            var sd1 = door1.AddComponent<SimpleDoor>();
            sd1.startsLocked = true;
            sd1.openAngle    = 90f;
            sd1.openOnUnlock = true;
            kpd.linkedDoor   = sd1;

            // Gas warning sign near door
            var warn = SmallCube(P,"GasWarningSign",
                new Vector3(-0.9f, 2.1f, z2 - 0.05f),
                new Vector3(0.6f, 0.35f, WT*0.5f), new Color(0.85f,0.75f,0.1f));
            var wInsp = warn.AddComponent<InspectableObject>();
            wInsp.prompt = "Read warning sign";
            wInsp.inspectionText = "SECTOR B MAINTENANCE ACCESS\nToxic pressure leak detected. Respiratory protection required beyond this point.";

            // Ambient barrel/crate
            Cube(P,"Debris_Crate_A",new Vector3( 3f,0.3f,-2f),  new Vector3(0.6f,0.6f,0.6f),CW);
            Cube(P,"Debris_Crate_B",new Vector3(-3f,0.4f, 1.5f),new Vector3(0.5f,0.8f,0.5f),CW);

            // Health kit — first one is in the start room so the player sees how they work
            var hk0 = SmallCube(P,"HealthKit_Start",
                new Vector3(4f,0.12f,-1f), new Vector3(0.22f,0.10f,0.16f),
                new Color(0.85f,0.10f,0.10f));
            var piHK0 = hk0.AddComponent<PickupItem>();
            piHK0.itemKind = ItemKind.HealthKit; piHK0.displayName = "Health Kit"; piHK0.amount = 1;

            // Stimulant pill — temporary infinite stamina (use from inventory or press P)
            var pill0 = SmallCube(P,"StaminaPill_Start",
                new Vector3(4.4f,0.10f,-1.4f), new Vector3(0.12f,0.08f,0.12f),
                new Color(0.20f,0.80f,0.90f));
            var piPill0 = pill0.AddComponent<PickupItem>();
            piPill0.itemKind = ItemKind.StaminaPill; piPill0.displayName = "Stimulant Pill"; piPill0.amount = 1;

            // Glass bottles — found early so the player has them before the blind enemy.
            // Throw with [F] to make noise elsewhere and lure sound-hunting enemies away.
            var bottles0 = SmallCube(P,"GlassBottles_Start",
                new Vector3(-4f,0.14f,-1f), new Vector3(0.12f,0.28f,0.12f),
                new Color(0.40f,0.65f,0.40f));
            var piBottles0 = bottles0.AddComponent<PickupItem>();
            piBottles0.itemKind = ItemKind.GlassBottle; piBottles0.displayName = "Glass Bottles"; piBottles0.amount = 3;

            // Hiding locker against the west wall
            BuildLocker(P, "Locker_Start", new Vector3(-3.4f, 0f, 2.2f), 180f);

            // Overhead light — start room is lit so player can orient themselves
            PointLight(P,"StartRoom_Light",
                new Vector3(0f, 2.8f, 0f),
                new Color(0.95f, 0.88f, 0.70f), range: 9f, intensity: 1.8f);
        }

        // ════════════════════════════════════════════════════════════════════
        // ROOM 2 — GAS ROOM   x[-7,7]  z[7,19]  h=3.5
        // ════════════════════════════════════════════════════════════════════
        static void BuildGasRoom()
        {
            var P = Section("Level_GasRoom");
            var G = Child(P, "Geometry");

            float x1=-7, x2=7, z1=7, z2=19, h=3.5f;

            Floor  (G,"GasRoom_Floor",   x1,x2,z1,z2);
            Ceiling(G,"GasRoom_Ceiling", x1,x2,z1,z2, h);

            // South wall — entry from corridor (open gap centered at x=0)
            WallX(G,"GasRoom_Wall_S", z1, x1,x2, h, 0f, CWG);
            // North wall — exit door at x=0
            WallX(G,"GasRoom_Wall_N", z2, x1,x2, h, 0f, CWG);
            WallZ(G,"GasRoom_Wall_W", x1, z1,z2, h, NaN, CWG);
            WallZ(G,"GasRoom_Wall_E", x2, z1,z2, h, NaN, CWG);

            // Corridor 2 (open)
            var GC = Child(P,"Corridor2_Geometry");
            BuildCorridor(GC,"Corridor2",-1.25f,1.25f, z2,23f, h-0.5f, CW);

            // ── Gas hazard trigger ──
            var gasGO = Spawn("ToxicGasVolume");
            gasGO.transform.SetParent(P);
            gasGO.transform.position = new Vector3(0, h*0.5f, (z1+z2)*0.5f);
            var bc = gasGO.AddComponent<BoxCollider>();
            bc.size = new Vector3(x2-x1, h, z2-z1);
            bc.isTrigger = true;
            _gasVolume = gasGO.AddComponent<ToxicGasVolume>();
            _gasVolume.damagePerSecond = 8f;

            // ── 3 Valves ──
            _gasValves[0] = BuildValve(P,"GasRoom_Valve_01", new Vector3(-4.5f, 1.1f, 10f));
            _gasValves[1] = BuildValve(P,"GasRoom_Valve_02", new Vector3( 0.0f, 1.1f, 13f));
            _gasValves[2] = BuildValve(P,"GasRoom_Valve_03", new Vector3( 5.0f, 1.1f, 16.5f));

            // GasValveManager
            var vmGO = Spawn("GasValveManager");
            vmGO.transform.SetParent(P);
            var vm = vmGO.AddComponent<GasValveManager>();
            vm.valves     = _gasValves;
            vm.gasVolumes = new ToxicGasVolume[]{ _gasVolume };
            // linkedDoor wired after building: _doorGasExit
            foreach (var v in _gasValves) v.manager = vm;

            // Exit door (locked until valves closed)
            var door2 = Door(P,"Door_GasToFuse",
                new Vector3(0f, DH*0.5f, z2), new Vector3(DW,DH,WT*1.5f), CD);
            _doorGasExit = door2.AddComponent<SimpleDoor>();
            _doorGasExit.startsLocked = true;
            _doorGasExit.openAngle    = 90f;
            vm.linkedDoor = _doorGasExit;

            // Dead body in gas
            var body2 = Capsule(P,"GasRoom_Corpse",
                new Vector3(4f, 0.4f, 11f), new Vector3(0.45f,0.8f,0.45f), CBR);
            body2.transform.rotation = Quaternion.Euler(90,45,0);
            body2.AddComponent<InspectableObject>().inspectionText =
                "A technician. His mask cracked against the pipe. He never made it to the valve.";

            // Pipe/obstacle props
            Cube(G,"Pipe_A",new Vector3(-5.5f,1.0f, 9f), new Vector3(0.3f,2.0f,0.3f), CW);
            Cube(G,"Pipe_B",new Vector3( 5.5f,1.0f,15f), new Vector3(0.3f,2.0f,0.3f), CW);
            Cube(G,"Pipe_C",new Vector3( 0.0f,1.5f, 9f), new Vector3(8.0f,0.25f,0.25f), CW);
            Cube(G,"Control_Box",new Vector3(-6.5f,0.7f,14f), new Vector3(0.25f,1.4f,1.0f),new Color(0.2f,0.2f,0.2f));

            // Green/yellow hazard lighting — clearly visible.
            PointLight(P,"GasRoom_Light_A",
                new Vector3(-4f, 3.2f, 10f),
                new Color(0.65f, 0.78f, 0.40f), range: 9f, intensity: 1.3f);
            PointLight(P,"GasRoom_Light_B",
                new Vector3( 4f, 3.2f, 16f),
                new Color(0.65f, 0.78f, 0.40f), range: 9f, intensity: 1.3f);
        }

        // ════════════════════════════════════════════════════════════════════
        // ROOM 3 — FUSE SECTOR
        //   Hub:      x[-4,4]   z[23,31]
        //   Branch W: x[-14,-4] z[25,29]  → Fuse 1
        //   Branch N: x[-2,2]   z[31,41]  → Fuse 2
        //   Branch NW:x[-10,-2] z[35,41]  → Fuse 3
        //   Security door on EAST wall of hub (x=4) at z=27
        // ════════════════════════════════════════════════════════════════════
        static void BuildFuseSector()
        {
            var P = Section("Level_FuseSector");

            // ── HUB ──
            {
                var G = Child(P,"Hub_Geometry");
                float x1=-4,x2=4, z1=23,z2=31, h=3f;
                Floor  (G,"Hub_Floor",   x1,x2,z1,z2);
                Ceiling(G,"Hub_Ceiling", x1,x2,z1,z2,h);
                // South wall — open (corridor enters here)
                WallX(G,"Hub_Wall_S",z1, x1,x2,h, 0f, CW);
                // North wall — opening for Branch N at x=0
                WallX(G,"Hub_Wall_N",z2, x1,x2,h, 0f, CW);
                // West wall — opening for Branch W at z=27
                WallZ(G,"Hub_Wall_W",x1, z1,z2,h, 27f, CW);
                // East wall — security door at z=27
                WallZ(G,"Hub_Wall_E",x2, z1,z2,h, 27f, CW);

                // Security entry door in the east wall (x=4) at z=27.
                // FuseBox is on the NORTH wall so it never blocks the doorway.
                // destroyDoorOnActivate = true: door GameObject is destroyed when powered,
                // leaving the wall gap completely clear — no sliding mechanics to go wrong.
                var secDoor = Door(P,"Door_FuseToSecurity",
                    new Vector3(x2, DH*0.5f, 27f), new Vector3(WT*1.5f,DH,DW), CD);
                _doorSecurityEntry = secDoor.AddComponent<SimpleDoor>();
                _doorSecurityEntry.startsLocked      = true;
                _doorSecurityEntry.interactionMode   = SimpleDoor.InteractionMode.LockedOnly;
                _doorSecurityEntry.moveType          = SimpleDoor.MoveType.Slide; // kept in case destroyDoor=false
                _doorSecurityEntry.slideOffset       = new Vector3(0f, 0f, 3.0f);

                // Fuse box on the NORTH wall (z=31), right side (x=2) — away from the door
                var fbCube = SmallCube(P,"FuseBox_Main",
                    new Vector3(2f, 1.2f, z2 - WT * 0.5f),
                    new Vector3(0.5f, 0.7f, WT*0.8f), CFB);
                _fuseBox = fbCube.AddComponent<FuseBoxReceiver>();
                _fuseBox.requiredFuses        = 3;
                _fuseBox.destroyDoorOnActivate = true;
                _fuseBox.linkedDoor           = _doorSecurityEntry;

                // Some cover debris
                Cube(P,"Hub_Crate_A", new Vector3(-2f,0.35f,26f),new Vector3(0.7f,0.7f,0.7f),CW);
                Cube(P,"Hub_Crate_B", new Vector3( 2f,0.35f,29f),new Vector3(0.7f,0.7f,0.7f),CW);

                // Visible light for the post-gas feeding encounter.
                PointLight(P,"Lights_PostGasRoom", new Vector3(0f,2.8f,27f),
                    new Color(0.85f,0.70f,0.45f), 10f, 1.4f);

                // ── POST-GAS CORPSE-FEEDING ENCOUNTER ──
                // A corpse + a low-HP regular zombie that feeds on it. Both start INACTIVE and
                // are revealed by a one-shot trigger at the hub entrance, so the player actually
                // sees the feeding (it won't finish before they arrive).
                var feedCorpse = Capsule(P,"Corpse_PostGasRoom",
                    new Vector3(-1.8f,0.4f,27f), new Vector3(0.45f,0.8f,0.45f), CBR);
                feedCorpse.transform.rotation = Quaternion.Euler(90,30,0);
                var corpseComp = feedCorpse.AddComponent<Corpse>();
                corpseComp.feedValue = 50f; corpseComp.lifetime = 600f;
                feedCorpse.SetActive(false);

                var feeder = EnemyCapsule(P,"Zombie_PostGasFeeder", new Vector3(-1.2f,0f,27f), CZO);
                var rz = feeder.AddComponent<RegularZombie>();
                rz.startHealthFraction = 0.30f; // ~30% HP
                rz.feedDuration        = 5f;
                feeder.SetActive(false);

                var encGO = new GameObject("Trigger_PostGasFeedingEncounter");
                encGO.transform.SetParent(P);
                encGO.transform.position = new Vector3(0f, 1.1f, 24f);
                var encBc = encGO.AddComponent<BoxCollider>();
                encBc.size = new Vector3(4f, 2.2f, 2f); encBc.isTrigger = true;
                var enc = encGO.AddComponent<CorpseFeedingEncounterTrigger>();
                enc.zombie = feeder; enc.corpse = feedCorpse;
                Undo.RegisterCreatedObjectUndo(encGO, "Trigger_PostGasFeedingEncounter");
            }

            // ── BRANCH WEST (Fuse 1 + BlindSoundEnemy + Vent) ──
            {
                var G = Child(P,"BranchWest_Geometry");
                float x1=-14,x2=-4, z1=25,z2=29, h=3f;
                Floor  (G,"BranchW_Floor",   x1,x2,z1,z2);
                Ceiling(G,"BranchW_Ceiling", x1,x2,z1,z2,h);
                WallX(G,"BranchW_Wall_S",z1, x1,x2,h, NaN,CW);
                // North wall: vent shaft opening at x=-8 (width DW=1.5m, restricted to 1.15m tall)
                WallX(G,"BranchW_Wall_N",z2, x1,x2,h, -8f,CW);
                // Filler block reduces the full-height (2.4m) gap to 1.15m — crouch required
                MarkNavStatic(Cube(G,"BranchW_VentShaft_Entry",
                    new Vector3(-8f, 1.15f + (DH - 1.15f) * 0.5f, z2),
                    new Vector3(DW, DH - 1.15f, WT), CC));
                WallZ(G,"BranchW_Wall_W",x1, z1,z2,h, NaN,CW);   // dead end
                WallZ(G,"BranchW_Wall_E",x2, z1,z2,h, 27f, CW);  // entry from hub

                // ── VENT CRAWLSPACE ──────────────────────────────────────────
                // Low-ceiling section along the south wall (z[25,26.5]).
                // Blocks STANDING players (CC top = 1.8m > vent ceiling bottom = 1.15m).
                // CROUCHING players fit (CC top = 0.9m < 1.15m). [C] key to crouch.
                //
                // Layout:
                //   Main room (north half): z[26.5,29]  — BlindSoundEnemy patrols here
                //   Vent passage (south):   z[25,26.5]  — crouch-only, fuse at west end
                //   Vent grate (mid-vent):  x=-5, blocks westward progress until broken

                // Vent ceiling slab — center y=1.425, thickness=0.25 → bottom at y=1.30m.
                // Matches the note's stated "1.3m clearance". Blocks standing player
                // (CC top=1.8m) and the 2m-tall enemy, but a crouched player (top=0.9m)
                // passes with a generous 0.4m gap.
                MarkNavStatic(Cube(G,"BranchW_VentCeiling",
                    new Vector3(-9f, 1.425f, 25.7f),
                    new Vector3(10f, 0.25f, 1.45f),
                    new Color(0.22f, 0.22f, 0.22f)));

                // Decorative pipe running through the vent ceiling (visual cue)
                Cube(G,"BranchW_VentPipe_A",
                    new Vector3(-7f, 1.08f, 25.7f),
                    new Vector3(0.18f, 0.18f, 1.5f),
                    new Color(0.32f, 0.32f, 0.32f));
                Cube(G,"BranchW_VentPipe_B",
                    new Vector3(-11.5f, 1.08f, 25.7f),
                    new Vector3(0.18f, 0.18f, 1.5f),
                    new Color(0.32f, 0.32f, 0.32f));

                // (Vent grate removed — it blocked the crawl to the fuse and got in the way of
                //  the blind-enemy encounter. The crawlspace is now open.)

                // Low-ceiling crouch lock over the vent passage (z[25,26.5], ceiling 1.30m).
                MakeCrouchZone(P, "CrouchZone_BranchW_Vent",
                    new Vector3(-9f, 1.0f, 25.7f), new Vector3(10.5f, 2.5f, 1.6f));

                // Note posted at the vent entrance
                var ventNote = SmallCube(P,"BranchW_VentNote",
                    new Vector3(-4.3f, 0.85f, 26.2f),
                    new Vector3(0.04f, 0.22f, 0.16f),
                    new Color(0.82f, 0.78f, 0.62f));
                var vn = ventNote.AddComponent<NoteInteractable>();
                vn.prompt = "Read warning";
                vn.noteTitle = "MAINTENANCE CRAWLSPACE — SECTOR B-WEST";
                vn.noteBody =
                    "MAXIMUM CLEARANCE: 1.3m\n" +
                    "FULL PROTECTIVE GEAR REQUIRED\n\n" +
                    "The specimen in this sector is acoustically sensitive.\n" +
                    "It cannot see you. It WILL hear you.\n\n" +
                    "STAY LOW. STAY SILENT.\n" +
                    "Do NOT discharge weapons in the duct.";

                // Fuse 1 — at the far (west) end of the vent passage
                // Player must crawl past the grate to reach it
                var f1 = SmallCube(P,"Fuse_01", new Vector3(-12f,0.18f,25.5f), Vector3.one*0.25f, CFU);
                var pi1 = f1.AddComponent<PickupItem>();
                pi1.itemKind=ItemKind.Fuse; pi1.displayName="Fuse"; pi1.amount=1;

                // (Shelf removed — it was blocking the blind enemy / the first encounter.)

                // BlindSoundEnemy guards the main room (north half)
                // Crouching + silence = invisible. Sprint/axe/gun = detected.
                var bse = EnemyCapsule(P,"BlindEnemy_BranchW",
                    new Vector3(-9f,0f,27.5f),
                    new Color(0.50f,0.32f,0.12f));
                bse.AddComponent<BlindSoundEnemy>();

                // Broken glass on the floor near the vent mouth — crunches underfoot
                // and gives you away EVEN while crouching. Forces the player to either
                // route around it or accept being heard.
                var glass = Cube(P,"BranchW_GlassShards",
                    new Vector3(-6.5f, 0.02f, 26.8f),
                    new Vector3(2.2f, 0.04f, 1.6f),
                    new Color(0.55f, 0.62f, 0.68f, 1f));
                var gShards = glass.AddComponent<GlassShards>();
                gShards.noiseRadius = 9f;

                // ── ONE-WAY SHORTCUT DOOR at the hub entrance (x=-4, z=27) ── (RE-style)
                // Starts CLOSED + LOCKED and can NEVER be opened from the hub side. You reach
                // this storage room the long way — through the CRAWLSPACE (Branch N → Branch NW
                // → the north vent shaft) — meet the blind specimen, take Fuse 1, then unlock
                // the door from the INSIDE handle to open a shortcut back to the hub.
                var shortcutDoor = Door(P,"BranchW_ShortcutDoor",
                    new Vector3(x2, DH*0.5f, 27f), new Vector3(WT*1.5f, DH, DW), CD);
                var td = shortcutDoor.AddComponent<SimpleDoor>();
                td.startsLocked    = true;   // locked from the start
                td.startOpen       = false;  // closed
                td.interactionMode = SimpleDoor.InteractionMode.LockedOnly; // never togglable by clicking
                td.moveType        = SimpleDoor.MoveType.Slide;
                td.slideOffset     = new Vector3(0f, DH + 0.2f, 0f);        // slides up when unlocked

                // Inside-only handle — the ONLY thing that can unlock/open this door, and it's
                // unreachable from the hub (it sits on the room's inner face of the wall).
                var handle = SmallCube(P,"BranchW_DoorHandle",
                    new Vector3(x2 - 0.2f, 1.2f, 28.2f), new Vector3(0.12f,0.3f,0.22f),
                    new Color(0.75f,0.62f,0.2f));
                var hpb = handle.AddComponent<PushButton>();
                hpb.linkedDoor = td;
                hpb.action     = PushButton.ButtonAction.UnlockAndOpen;
                hpb.prompt     = "Unlock the door";
            }

            // ── BRANCH NORTH (Fuse 2 at far end) ──
            {
                var G = Child(P,"BranchNorth_Geometry");
                float x1=-2,x2=2, z1=31,z2=41, h=3f;
                Floor  (G,"BranchN_Floor",   x1,x2,z1,z2);
                Ceiling(G,"BranchN_Ceiling", x1,x2,z1,z2,h);
                WallX(G,"BranchN_Wall_S",z1, x1,x2,h, 0f, CW);   // entry from hub
                WallX(G,"BranchN_Wall_N",z2, x1,x2,h, NaN,CW);   // dead end
                WallZ(G,"BranchN_Wall_W",x1, z1,z2,h, 37f, CW);  // opening to Branch NW
                WallZ(G,"BranchN_Wall_E",x2, z1,z2,h, NaN,CW);

                // Fuse 2 at north end
                var f2 = SmallCube(P,"Fuse_02", new Vector3(0f,0.2f,40f), Vector3.one*0.25f, CFU);
                var pi2 = f2.AddComponent<PickupItem>();
                pi2.itemKind=ItemKind.Fuse; pi2.displayName="Fuse"; pi2.amount=1;

                // Zombie guard
                var zb = EnemyCapsule(P,"Zombie_01", new Vector3(0f,0f,36f), CZO);
                zb.AddComponent<RegularZombie>();
            }

            // ── BRANCH NW off North arm (Fuse 3) ──
            {
                var G = Child(P,"BranchNW_Geometry");
                float x1=-10,x2=-2, z1=35,z2=41, h=3f;
                Floor  (G,"BranchNW_Floor",   x1,x2,z1,z2);
                Ceiling(G,"BranchNW_Ceiling", x1,x2,z1,z2,h);
                // South wall: vent shaft emerges here from Branch West (same opening at x=-8)
                WallX(G,"BranchNW_Wall_S",z1, x1,x2,h, -8f,CW);
                MarkNavStatic(Cube(G,"BranchNW_VentShaft_Exit",
                    new Vector3(-8f, 1.15f + (DH - 1.15f) * 0.5f, z1),
                    new Vector3(DW, DH - 1.15f, WT), CC));
                WallX(G,"BranchNW_Wall_N",z2, x1,x2,h, NaN,CW);
                WallZ(G,"BranchNW_Wall_W",x1, z1,z2,h, NaN,CW);  // dead end
                WallZ(G,"BranchNW_Wall_E",x2, z1,z2,h, 37f, CW); // entry from Branch N

                // Fuse 3
                var f3 = SmallCube(P,"Fuse_03", new Vector3(-8f,0.2f,38f), Vector3.one*0.25f, CFU);
                var pi3 = f3.AddComponent<PickupItem>();
                pi3.itemKind=ItemKind.Fuse; pi3.displayName="Fuse"; pi3.amount=1;

                Cube(P,"BranchNW_Cabinet",new Vector3(-7f,0.6f,36f),new Vector3(0.3f,1.2f,0.8f),CW);
            }

            // ── NORTH VENT SHAFT (Branch West → Branch NW shortcut) ──────────
            // Crouching-only passage: ceiling 1.15m, enemies (height 2m) cannot enter.
            // Opens through Branch West north wall (z=29) and Branch NW south wall (z=35).
            // Player path: enter south vent → Fuse 1 → come back → sneak to north wall
            // → crawl shaft → emerge in Branch NW → Fuse 3 nearby.
            {
                var G = Child(P,"VentShaft_Geometry");
                const float vCeiling = 1.15f;
                float vx1=-8.75f, vx2=-7.25f, vz1=29f, vz2=35f;

                Floor  (G,"VentShaft_Floor",   vx1,vx2,vz1,vz2);
                MarkNavStatic(Cube(G,"VentShaft_Ceiling",
                    new Vector3((vx1+vx2)*0.5f, vCeiling - WT*0.5f, (vz1+vz2)*0.5f),
                    new Vector3(vx2-vx1, WT, vz2-vz1),
                    new Color(0.14f,0.14f,0.14f)));
                WallZ(G,"VentShaft_Wall_W", vx1, vz1,vz2, vCeiling, NaN, CW);
                WallZ(G,"VentShaft_Wall_E", vx2, vz1,vz2, vCeiling, NaN, CW);

                // Low-ceiling crouch lock over the north shaft (ceiling 1.15m).
                MakeCrouchZone(P, "CrouchZone_VentShaft",
                    new Vector3(-8f, 1.0f, 32f), new Vector3(1.7f, 2.5f, 6.4f));

                // Narrow point light — faint green glow so it's not pitch black
                PointLight(G,"VentShaft_Light",
                    new Vector3(-8f, 0.9f, 32f),
                    new Color(0.5f, 0.8f, 0.5f), range: 5f, intensity: 0.4f);

                // Scrawled note at the Branch West entry
                var noteGO = SmallCube(P,"VentShaft_Note",
                    new Vector3(-7.5f, 0.65f, 29.5f),
                    new Vector3(0.04f, 0.18f, 0.14f),
                    new Color(0.82f, 0.78f, 0.62f));
                var sn = noteGO.AddComponent<NoteInteractable>();
                sn.prompt    = "Read scratchings";
                sn.noteTitle = "CRAWLSPACE B-7 → NW";
                sn.noteBody  =
                    "If you found this, crawl through.\n" +
                    "Shaft runs 6 metres north — exits Sector NW.\n\n" +
                    "They can't follow you in here.\n" +
                    "Stay low.";
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // ROOM 4 — SECURITY ROOM   x[4,11]  z[24,30]  h=3
        // ════════════════════════════════════════════════════════════════════
        static void BuildSecurityRoom()
        {
            var P = Section("Level_SecurityRoom");
            var G = Child(P,"Geometry");

            float x1=4,x2=11, z1=24,z2=30, h=3f;

            Floor  (G,"Sec_Floor",   x1,x2,z1,z2);
            Ceiling(G,"Sec_Ceiling", x1,x2,z1,z2,h);

            WallX(G,"Sec_Wall_S",z1, x1,x2,h, NaN,CWS); // south — solid
            WallX(G,"Sec_Wall_N",z2, x1,x2,h, 9.75f,CWS); // north — exit
            WallZ(G,"Sec_Wall_W",x1, z1,z2,h, 27f,CWS);   // west — entry from hub
            WallZ(G,"Sec_Wall_E",x2, z1,z2,h, NaN,CWS);   // east — solid

            // Corridor 3 + entry to final room
            var GC = Child(P,"Corridor3_Geometry");
            BuildCorridor(GC,"Corridor3", 8.5f,11f, z2,35f, h, CWS);

            // Security exit door (push button)
            var door3 = Door(P,"Door_SecToFinal",
                new Vector3(9.75f, DH*0.5f, z2), new Vector3(DW,DH,WT*1.5f), CD);
            _doorSecurityExit = door3.AddComponent<SimpleDoor>();
            _doorSecurityExit.startsLocked = true;
            _doorSecurityExit.openAngle    = 90f;

            // Push button beside door
            var btn = SmallCube(P,"Button_SecExit",
                new Vector3(10.8f,1.1f, z2 - 0.1f),
                new Vector3(0.18f,0.22f,WT*0.6f), new Color(0.1f,0.7f,0.1f));
            var pb = btn.AddComponent<PushButton>();
            pb.linkedDoor = _doorSecurityExit;
            pb.action     = PushButton.ButtonAction.UnlockAndOpen;

            // Pistol pickup
            var gun = SmallCube(P,"Pistol_Pickup",
                new Vector3(5.5f,0.15f,25.5f), new Vector3(0.22f,0.09f,0.42f), CGN);
            var piGun = gun.AddComponent<PickupItem>();
            piGun.itemKind = ItemKind.Pistol;
            piGun.displayName = "Pistol";
            piGun.pickupMessage = "You picked up a worn Soviet military pistol.";

            // Ammo pickup
            var ammo = SmallCube(P,"Ammo_Pickup",
                new Vector3(5.5f,0.15f,26.3f), new Vector3(0.2f,0.1f,0.14f), CAM);
            var piAmmo = ammo.AddComponent<PickupItem>();
            piAmmo.itemKind = ItemKind.Ammo9mm;
            piAmmo.displayName = "9mm Ammo";
            piAmmo.amount = 12;
            piAmmo.pickupMessage = "You picked up 9mm ammunition.";

            // Radio detector pickup
            var radio = SmallCube(P,"Radio_Pickup",
                new Vector3(6.5f,0.15f,25.5f), new Vector3(0.25f,0.12f,0.15f), CRD);
            var piRadio = radio.AddComponent<PickupItem>();
            piRadio.itemKind = ItemKind.RadioDetector;
            piRadio.displayName = "Radio Detector";
            piRadio.pickupMessage = "You picked up a modified field radio. The screen is cracked, but it reacts to movement nearby.";

            // Storage table prop
            Cube(P,"Sec_Table",   new Vector3(5f,0.45f,28f),new Vector3(2.5f,0.06f,1f),CW);
            Cube(P,"Sec_TableLeg",new Vector3(5f,0.22f,28f),new Vector3(0.06f,0.44f,0.06f),CW);

            // Dead soldier in corner
            var body3 = Capsule(P,"Sec_DeadSoldier",
                new Vector3(10.4f,0.35f,29f),new Vector3(0.4f,0.75f,0.4f),CBR);
            body3.transform.rotation = Quaternion.Euler(90,60,0);

            // Health kit on the table (reward for reaching this room)
            var hkSec = SmallCube(P,"HealthKit_Security",
                new Vector3(6f,0.50f,28f), new Vector3(0.22f,0.10f,0.16f),
                new Color(0.85f,0.10f,0.10f));
            var piHKSec = hkSec.AddComponent<PickupItem>();
            piHKSec.itemKind = ItemKind.HealthKit; piHKSec.displayName = "Health Kit"; piHKSec.amount = 1;

            // ── Crafting ingredients on the table: silencer + grenade-making supplies ──
            // (Craft with [K]: Silencer+Pistol → silenced pistol; Grenade+Coolant/Fuel → freeze/fire.)
            var sil = SmallCube(P,"Silencer_Pickup", new Vector3(4f,0.50f,28f),
                new Vector3(0.1f,0.1f,0.3f), new Color(0.25f,0.25f,0.28f));
            var piSil = sil.AddComponent<PickupItem>();
            piSil.itemKind = ItemKind.Silencer; piSil.displayName = "Silencer"; piSil.amount = 1;

            var gr1 = SmallCube(P,"Grenade_Pickup_A", new Vector3(4.5f,0.50f,28.4f),
                new Vector3(0.16f,0.18f,0.16f), new Color(0.30f,0.40f,0.25f));
            var piGr1 = gr1.AddComponent<PickupItem>();
            piGr1.itemKind = ItemKind.Grenade; piGr1.displayName = "Grenade"; piGr1.amount = 2;

            var cool = SmallCube(P,"Coolant_Pickup", new Vector3(4.5f,0.50f,27.6f),
                new Vector3(0.14f,0.22f,0.14f), new Color(0.40f,0.70f,0.90f));
            var piCool = cool.AddComponent<PickupItem>();
            piCool.itemKind = ItemKind.Coolant; piCool.displayName = "Coolant"; piCool.amount = 1;

            var fuel = SmallCube(P,"Fuel_Pickup", new Vector3(5f,0.50f,27.6f),
                new Vector3(0.16f,0.20f,0.14f), new Color(0.80f,0.50f,0.10f));
            var piFuel = fuel.AddComponent<PickupItem>();
            piFuel.itemKind = ItemKind.Fuel; piFuel.displayName = "Fuel"; piFuel.amount = 1;

            // Exploding zombie — dormant until player picks up the pistol (also in this room).
            // Placed at the far end so the player has time to grab items before it activates.
            var ez = EnemyCapsule(P,"ExplodingZombie_Security",
                new Vector3(10f, 0f, 29f), new Color(0.85f, 0.35f, 0.05f));
            var ezComp = ez.AddComponent<ExplodingZombie>();
            ezComp.requiresPistol  = true;
            ezComp.explosionRadius = 4.5f;
            ezComp.explosionDamage = 70f;
            body3.AddComponent<InspectableObject>().inspectionText =
                "Another soldier. He managed to lock the door before they got to him.";

            // (Keycard reader removed — the push button already opens the exit door.)

            // ── Night Vision Goggles pickup ───────────────────────────────
            // The security room is dark — night vision is the key to surviving beyond here.
            var nvGO = SmallCube(P,"NightVisionGoggles_Pickup",
                new Vector3(9f, 0.16f, 28.5f),
                new Vector3(0.28f, 0.12f, 0.18f),
                new Color(0.15f, 0.55f, 0.25f));
            var piNV = nvGO.AddComponent<PickupItem>();
            piNV.itemKind       = ItemKind.NightVisionGoggles;
            piNV.displayName    = "Night Vision Goggles";
            piNV.pickupMessage  = "You picked up military-issue night vision goggles. Find batteries to power them.";

            // Batteries (3× so the player has 90 seconds total runtime)
            var batGO = SmallCube(P,"Battery_Pack_Pickup",
                new Vector3(9.4f, 0.12f, 28.5f),
                new Vector3(0.12f, 0.10f, 0.18f),
                new Color(0.12f, 0.60f, 0.60f));
            var piBat = batGO.AddComponent<PickupItem>();
            piBat.itemKind      = ItemKind.Battery;
            piBat.displayName   = "Battery";
            piBat.amount        = 3;
            piBat.pickupMessage = "3 batteries. Each powers the night vision goggles for 30 seconds.";

            // Note explaining the darkness / NV mechanic
            var darkNote = SmallCube(P,"DarkZone_Warning",
                new Vector3(8.5f, 1.0f, 28.3f),
                new Vector3(0.04f, 0.22f, 0.16f),
                new Color(0.82f, 0.78f, 0.62f));
            var dn = darkNote.AddComponent<NoteInteractable>();
            dn.prompt     = "Read notice";
            dn.noteTitle  = "SECTOR C — POWER FAILURE";
            dn.noteBody   =
                "Emergency lighting has failed beyond Checkpoint 4.\n\n" +
                "Night vision equipment is MANDATORY for further access.\n" +
                "Each battery cell provides approximately 30 seconds of operation.\n\n" +
                "[N] — Toggle night vision\n" +
                "[Tab] — Open inventory";

            // Red emergency light — visible for gameplay.
            PointLight(P,"SecRoom_EmergencyLight",
                new Vector3(7.5f, 2.8f, 27f),
                new Color(0.95f, 0.25f, 0.20f), range: 9f, intensity: 1.1f);
        }

        // ════════════════════════════════════════════════════════════════════
        // ROOM 5 — FINAL COMBAT ROOM   x[4,16]  z[35,45]  h=3.5
        // ════════════════════════════════════════════════════════════════════
        static void BuildFinalCombatRoom()
        {
            var P = Section("Level_FinalRoom");
            var G = Child(P,"Geometry");

            float x1=4,x2=16, z1=35,z2=45, h=3.5f;

            Floor  (G,"Final_Floor",   x1,x2,z1,z2);
            Ceiling(G,"Final_Ceiling", x1,x2,z1,z2,h);

            // South wall — entry from corridor
            WallX(G,"Final_Wall_S",z1, x1,x2,h, 9.75f, CWF);
            // North wall — vent opening at x=10.25
            WallX(G,"Final_Wall_N",z2, x1,x2,h, 10.25f, CWF);
            WallZ(G,"Final_Wall_W",x1, z1,z2,h, NaN, CWF);
            WallZ(G,"Final_Wall_E",x2, z1,z2,h, NaN, CWF);

            // Entry door (slides open from security room corridor)
            var door4 = Door(P,"Door_FinalEntry",
                new Vector3(9.75f, DH*0.5f, z1), new Vector3(DW,DH,WT*1.5f), CD);
            _doorFinalEntry = door4.AddComponent<SimpleDoor>();
            _doorFinalEntry.startsLocked = false;
            _doorFinalEntry.startOpen    = true;

            // Combat lighting — this room had none. Cold white so the fight is readable.
            PointLight(G,"Final_Light_A", new Vector3(8f, 3.2f, 39f), new Color(0.85f,0.85f,0.9f), 11f, 1.3f);
            PointLight(G,"Final_Light_B", new Vector3(13f,3.2f, 42f), new Color(0.85f,0.85f,0.9f), 11f, 1.3f);

            // ── Enemies ──
            var z1go = EnemyCapsule(P,"Zombie_02", new Vector3(8f,  0f, 39f), CZO);
            z1go.AddComponent<RegularZombie>();

            var z2go = EnemyCapsule(P,"Zombie_03", new Vector3(13f, 0f, 42f), CZO);
            z2go.AddComponent<RegularZombie>();

            var rush = EnemyCapsule(P,"Exploder_01", new Vector3(10f, 0f, 43f), CRU);
            var er   = rush.AddComponent<ExplodingRusher>();
            er.moveSpeed       = 4.5f;
            er.explosionDamage = 40f;

            // Acid-spitter at the back — a RANGED threat. Use the cover pillars/crates to
            // break line of sight while you close in, or it'll puddle the floor with acid.
            var acid = EnemyCapsule(P,"AcidZombie_01", new Vector3(14f, 0f, 44f),
                new Color(0.40f, 0.70f, 0.20f));
            acid.AddComponent<AcidZombie>();

            // ── Cover / obstacles ──
            Cube(P,"Cover_Pillar_A",new Vector3(7f,  0.9f,39f),new Vector3(0.6f,1.8f,0.6f),CW);
            Cube(P,"Cover_Pillar_B",new Vector3(13f, 0.9f,39f),new Vector3(0.6f,1.8f,0.6f),CW);
            Cube(P,"Cover_Crate_A", new Vector3(9f,  0.4f,41f),new Vector3(0.8f,0.8f,0.8f),CW);
            Cube(P,"Cover_Crate_B", new Vector3(12f, 0.4f,37f),new Vector3(0.8f,0.8f,0.8f),CW);
            Cube(P,"Cover_Drum",    new Vector3(6f,  0.4f,43f),new Vector3(0.5f,0.8f,0.5f),CW);

            // ── Breakable vent barricade on north wall ──
            var vent = Cube(P,"VentBarricade",
                new Vector3(10.25f, DH*0.4f, z2),
                new Vector3(DW, DH*0.8f, WT*2f), CBR);
            var bb = vent.AddComponent<BreakableBarricade>();
            bb.maxHealth       = 50f;
            bb.onBreakMessage  = "The boards splinter. The vent is open.";
            bb.prompt          = "Barricaded vent";

            // Vent opening label
            SmallCube(P,"VentSign",
                new Vector3(10.25f, DH+0.15f, z2),
                new Vector3(0.6f,0.18f,WT*0.4f),
                new Color(0.7f,0.7f,0.1f));
        }

        // ════════════════════════════════════════════════════════════════════
        // ROOM 6 — VENT ESCAPE   x[9.5,11]  z[45,53]  h=1.5
        // ════════════════════════════════════════════════════════════════════
        static void BuildVentEscape()
        {
            var P = Section("Level_VentEscape");
            var G = Child(P,"Geometry");

            float x1=9.5f,x2=11f, z1=45,z2=53, h=1.5f;

            Floor  (G,"Vent_Floor",   x1,x2,z1,z2);
            Ceiling(G,"Vent_Ceiling", x1,x2,z1,z2,h);
            // (No south wall — the final room's north wall + VentBarricade is the entrance.)
            // North wall OPENS onward into the dark maze section (no longer the demo end).
            WallX(G,"Vent_Wall_N",z2, x1,x2,h, 10.25f, CW);
            WallZ(G,"Vent_Wall_W",x1, z1,z2,h, NaN, CW);
            WallZ(G,"Vent_Wall_E",x2, z1,z2,h, NaN, CW);

            // Low-ceiling crouch lock over the escape tunnel (z[45,53], ceiling 1.5m).
            MakeCrouchZone(P, "CrouchZone_VentEscape",
                new Vector3(10.25f, 1.0f, 49f), new Vector3(1.8f, 2.5f, 8f));

            // Sign hinting the route continues (the demo end moved to the spitter gallery).
            SmallCube(P,"Vent_OnwardSign",
                new Vector3(10.25f, 1.0f, z2-0.4f),
                new Vector3(0.5f,0.18f,WT*0.4f),
                new Color(0.7f,0.7f,0.1f));
        }

        // ════════════════════════════════════════════════════════════════════
        // SECTION 7 — DARK MAZE   x[2,20]  z[58,76]  h=3   (pitch dark, NV required)
        // 3×3 cell grid (cells ~6×6). Gaps in the boundary walls carve branches + 2 loops.
        // ════════════════════════════════════════════════════════════════════
        static void BuildDarkMaze()
        {
            var P   = Section("Level_DarkMaze");
            var G   = Child(P, "Geometry");
            var INT = Child(P, "Maze_Interactables");
            var EN  = Child(P, "Maze_Enemies");
            var PK  = Child(P, "Maze_Pickups");

            Color mazeWall = new Color(0.18f, 0.16f, 0.20f);

            float x1=2, x2=20, z1=58, z2=76, h=3f;

            // Connector up from the vent escape (z53 → maze entrance z58).
            BuildCorridor(G, "MazeConnector", 9.5f, 11f, 53f, 58f, h, mazeWall);

            Floor  (G, "Maze_Floor",   x1,x2,z1,z2);
            Ceiling(G, "Maze_Ceiling", x1,x2,z1,z2,h);

            // Outer walls: entrance gap south, exit doorway north.
            WallX(G,"Maze_Wall_S", z1, x1,x2, h, 10.25f, mazeWall);
            WallX(G,"Maze_Wall_N", z2, x1,x2, h, 10.25f, mazeWall);
            WallZ(G,"Maze_Wall_W", x1, z1,z2, h, NaN,    mazeWall);
            WallZ(G,"Maze_Wall_E", x2, z1,z2, h, NaN,    mazeWall);

            // ── Darkness zone: drops ambient to near-black ONLY while inside the maze ──
            var darkGO = new GameObject("MazeDarknessZone");
            darkGO.transform.SetParent(P);
            darkGO.transform.position = new Vector3((x1+x2)*0.5f, h*0.5f, (z1+z2)*0.5f);
            var darkBc = darkGO.AddComponent<BoxCollider>();
            darkBc.size = new Vector3(x2-x1, h*2f, z2-z1); darkBc.isTrigger = true;
            darkGO.AddComponent<MazeDarknessZone>();
            Undo.RegisterCreatedObjectUndo(darkGO, "MazeDarknessZone");

            // ── Interior boundary walls (gaps = passages) ──
            // Vertical x=8  (C0|C1): R0 solid · R1 gap@67 · R2 gap@73
            WallZ(G,"Maze_V8_R0",  8f, 58f,64f, h, NaN, mazeWall);
            WallZ(G,"Maze_V8_R1",  8f, 64f,70f, h, 67f, mazeWall);
            WallZ(G,"Maze_V8_R2",  8f, 70f,76f, h, 73f, mazeWall);
            // Vertical x=14 (C1|C2): R0 gap@61 · R1 gap@67 · R2 solid
            WallZ(G,"Maze_V14_R0", 14f, 58f,64f, h, 61f, mazeWall);
            WallZ(G,"Maze_V14_R1", 14f, 64f,70f, h, 67f, mazeWall);
            WallZ(G,"Maze_V14_R2", 14f, 70f,76f, h, NaN, mazeWall);
            // Horizontal z=64 (R0|R1): gaps @5 @11 @17
            WallX(G,"Maze_H64_C0", 64f, 2f,8f,   h, 5f,  mazeWall);
            WallX(G,"Maze_H64_C1", 64f, 8f,14f,  h, 11f, mazeWall);
            WallX(G,"Maze_H64_C2", 64f, 14f,20f, h, 17f, mazeWall);
            // Horizontal z=70 (R1|R2): gaps @5 @11 @17
            WallX(G,"Maze_H70_C0", 70f, 2f,8f,   h, 5f,  mazeWall);
            WallX(G,"Maze_H70_C1", 70f, 8f,14f,  h, 11f, mazeWall);
            WallX(G,"Maze_H70_C2", 70f, 14f,20f, h, 17f, mazeWall);

            // ── Exit door (north) — locked until all switches are on ──
            var exitDoor = Door(INT,"MazeExitDoor",
                new Vector3(10.25f, DH*0.5f, z2), new Vector3(DW, DH, WT*1.5f), CD);
            var msd = exitDoor.AddComponent<SimpleDoor>();
            msd.startsLocked = true; msd.openOnUnlock = true; msd.openAngle = 90f;

            // ── Switch manager + 4 switches (one per corner) ──
            var mgr = Child(INT,"MazeSwitchManager").gameObject.AddComponent<MazeSwitchManager>();
            mgr.linkedExitDoor = msd; mgr.linkedExitDoorName = "MazeExitDoor"; mgr.openDoorAutomatically = true;
            var sw1 = MakeMazeSwitch(INT,"MazeSwitch_01", new Vector3(2.4f, 1.2f, 61f), mgr);
            var sw2 = MakeMazeSwitch(INT,"MazeSwitch_02", new Vector3(19.6f,1.2f, 73f), mgr);
            var sw3 = MakeMazeSwitch(INT,"MazeSwitch_03", new Vector3(2.4f, 1.2f, 73f), mgr);
            var sw4 = MakeMazeSwitch(INT,"MazeSwitch_04", new Vector3(19.6f,1.2f, 61f), mgr);
            mgr.switches = new MazeSwitch[] { sw1, sw2, sw3, sw4 };

            // (Maze vents removed.)

            // ── Lockers ──
            BuildLocker(INT,"Locker_01", new Vector3(3.0f, 0f, 67f),   90f);
            BuildLocker(INT,"Locker_02", new Vector3(19f,  0f, 67f),  270f);
            BuildLocker(INT,"Locker_03", new Vector3(11f,  0f, 74.4f),180f);
            BuildLocker(INT,"Locker_04", new Vector3(5f,   0f, 59.2f),  0f);

            // ── Glass-shard floors (near objectives/routes) ──
            MakeGlassFloor(INT,"GlassShardFloor_01", new Vector3(5f, 0.04f,61f), new Vector3(3f,0.08f,3f));
            MakeGlassFloor(INT,"GlassShardFloor_02", new Vector3(16f,0.04f,72f), new Vector3(3f,0.08f,3f));
            MakeGlassFloor(INT,"GlassShardFloor_03", new Vector3(5f, 0.04f,73f), new Vector3(3f,0.08f,3f));
            MakeGlassFloor(INT,"GlassShardFloor_04", new Vector3(17f,0.04f,61f), new Vector3(3f,0.08f,3f));
            MakeGlassFloor(INT,"GlassShardFloor_05", new Vector3(11f,0.04f,65f), new Vector3(3f,0.08f,2.5f));

            // ── Blind zombies (each its own patrol area) ──
            var bzA = EnemyCapsule(EN,"BlindZombie_A", new Vector3(11f,0f,67f), new Color(0.30f,0.18f,0.34f));
            var aA  = bzA.AddComponent<BlindSoundEnemy>(); aA.wanderRadius = 6f;
            var bzB = EnemyCapsule(EN,"BlindZombie_B", new Vector3(17f,0f,67f), new Color(0.34f,0.16f,0.20f));
            var aB  = bzB.AddComponent<BlindSoundEnemy>(); aB.wanderRadius = 5f;

            // ── Battery pickups (10) ──
            Vector3[] bats = {
                new Vector3(4f,0.12f,60f),    new Vector3(6.5f,0.12f,62.5f), new Vector3(11f,0.12f,60.5f),
                new Vector3(16f,0.12f,61f),   new Vector3(18.5f,0.12f,66f),  new Vector3(17f,0.12f,72.5f),
                new Vector3(12.5f,0.12f,68f), new Vector3(5f,0.12f,72f),     new Vector3(7.5f,0.12f,74f),
                new Vector3(11f,0.12f,71f),
            };
            for (int i = 0; i < bats.Length; i++)
            {
                var b = SmallCube(PK, $"BatteryPickup_{i+1:00}", bats[i],
                    new Vector3(0.18f,0.12f,0.18f), new Color(0.85f,0.80f,0.15f));
                var pib = b.AddComponent<PickupItem>();
                pib.itemKind = ItemKind.Battery; pib.displayName = "Battery"; pib.amount = 1;
            }

            // ── Bottle pickups (6) ──
            Vector3[] bottles = {
                new Vector3(10.5f,0.14f,59f), new Vector3(8f,0.14f,66.5f), new Vector3(13f,0.14f,66.5f),
                new Vector3(4.5f,0.14f,68f),  new Vector3(15.5f,0.14f,73f),new Vector3(11f,0.14f,69f),
            };
            for (int i = 0; i < bottles.Length; i++)
            {
                var b = SmallCube(PK, $"BottlePickup_{i+1:00}", bottles[i],
                    new Vector3(0.12f,0.28f,0.12f), new Color(0.40f,0.65f,0.40f));
                var pib = b.AddComponent<PickupItem>();
                pib.itemKind = ItemKind.GlassBottle; pib.displayName = "Glass Bottle"; pib.amount = 1;
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // SECTION 8 — SPITTER GALLERY   x[4,20]  z[80,93]  h=3.5  (shotgun arena)
        // ════════════════════════════════════════════════════════════════════
        static void BuildSpitterGallery()
        {
            var P   = Section("Level_SpitterGallery");
            var G   = Child(P, "Geometry");
            var INT = Child(P, "SpitterGallery_Interactables");
            var EN  = Child(P, "SpitterGallery_Enemies");
            var PK  = Child(P, "SpitterGallery_Pickups");

            Color gWall   = new Color(0.20f,0.19f,0.17f);
            Color acidCol = new Color(0.40f,0.70f,0.20f);

            float x1=4, x2=20, z1=80, z2=93, h=3.5f;
            float zPartition = 85f; // splits SAFE prep room (south) from the COMBAT zone (north)

            // Connector from the maze exit (z76 → gallery entrance z80).
            BuildCorridor(G,"GalleryConnector", 9.5f,11f, 76f,80f, h, gWall);

            Floor  (G,"Gallery_Floor",   x1,x2,z1,z2);
            Ceiling(G,"Gallery_Ceiling", x1,x2,z1,z2,h);
            WallX(G,"Gallery_Wall_S", z1, x1,x2, h, 10.25f, gWall); // entrance gap
            WallX(G,"Gallery_Wall_N", z2, x1,x2, h, 10.25f, gWall); // exit doorway
            WallZ(G,"Gallery_Wall_W", x1, z1,z2, h, NaN,    gWall);
            WallZ(G,"Gallery_Wall_E", x2, z1,z2, h, NaN,    gWall);

            // ── Partition wall + door: the south half is a SAFE prep room. The spitters can't
            //    shoot through it, so you can gear up, buy upgrades, and choose your moment. ──
            WallX(G,"Gallery_Partition", zPartition, x1,x2, h, 10.25f, gWall);
            var partDoor = Door(INT,"Gallery_PartitionDoor",
                new Vector3(10.25f, DH*0.5f, zPartition), new Vector3(DW, DH, WT*1.5f), CD);
            var pd = partDoor.AddComponent<SimpleDoor>();
            pd.startsLocked = false; pd.startOpen = false; pd.openAngle = 90f;

            // ════════ SAFE PREP ROOM (z80–85) ════════
            // Supply terminal (the store — buy armor/jetpack here BEFORE the fight).
            // Big, bright, glowing cyan kiosk against the east wall so it's unmistakable.
            Color termCol = new Color(0.10f, 0.85f, 1.0f);
            var term = Cube(INT,"SupplyTerminal", new Vector3(18.2f,1.3f,82.5f),
                new Vector3(1.4f,2.6f,1.8f), termCol);
            var termRend = term.GetComponent<Renderer>();
            if (termRend != null)
            {
                var tm = termRend.sharedMaterial; // Cube() gave it a unique material
                tm.EnableKeyword("_EMISSION");
                tm.SetColor("_EmissionColor", termCol * 2f); // glows
            }
            term.AddComponent<SupplyTerminal>();
            // A spotlight so the kiosk stands out even from across the room.
            PointLight(G,"SupplyTerminal_Glow", new Vector3(16.5f,2.2f,82.5f), termCol, 8f, 2.2f);

            // Test cash stash — enough money for every store item.
            var cash = SmallCube(INT,"CashStash", new Vector3(16f,0.4f,83.5f),
                new Vector3(0.4f,0.25f,0.3f), new Color(0.2f,0.6f,0.3f));
            cash.AddComponent<CashPickup>().amount = 2000;

            // Shotgun + grenade launcher + ammo/ingredients (all in the safe room).
            var sg = SmallCube(PK,"Shotgun_Pickup", new Vector3(8f,0.2f,82f),
                new Vector3(1.2f,0.18f,0.25f), new Color(0.15f,0.15f,0.15f));
            sg.AddComponent<PickupItem>().itemKind = ItemKind.Shotgun;
            sg.GetComponent<PickupItem>().displayName = "Shotgun";

            var gl = SmallCube(PK,"GrenadeLauncher_Pickup", new Vector3(11f,0.2f,82f),
                new Vector3(0.9f,0.16f,0.2f), new Color(0.20f,0.28f,0.20f));
            gl.AddComponent<PickupItem>().itemKind = ItemKind.GrenadeLauncher;
            gl.GetComponent<PickupItem>().displayName = "Grenade Launcher";

            Pickup(PK,"ShotgunShells_01", new Vector3(6f,0.14f,83f),  new Color(0.65f,0.50f,0.10f), ItemKind.ShotgunShells, "Shotgun Shells", 6);
            Pickup(PK,"ShotgunShells_02", new Vector3(13f,0.14f,83f), new Color(0.65f,0.50f,0.10f), ItemKind.ShotgunShells, "Shotgun Shells", 6);
            Pickup(PK,"Grenade_Gallery",  new Vector3(12.5f,0.14f,84f),new Color(0.30f,0.40f,0.25f), ItemKind.Grenade, "Grenade", 3);
            Pickup(PK,"Coolant_Gallery",  new Vector3(13.5f,0.14f,84f),new Color(0.40f,0.70f,0.90f), ItemKind.Coolant, "Coolant", 2);
            Pickup(PK,"Fuel_Gallery",     new Vector3(14.5f,0.14f,84f),new Color(0.80f,0.50f,0.10f), ItemKind.Fuel,    "Fuel",    2);
            Pickup(PK,"HealthKit_Prep",   new Vector3(7f,0.14f,84f),   new Color(0.85f,0.10f,0.10f), ItemKind.HealthKit, "Health Kit", 1);

            // ════════ COMBAT ZONE (z85–93) ════════
            Cube(G,"Gallery_Cover_A", new Vector3(8f, 0.5f,88f), new Vector3(1.0f,1.0f,1.0f), CW);
            Cube(G,"Gallery_Cover_B", new Vector3(15f,0.5f,88f), new Vector3(1.0f,1.0f,1.0f), CW);
            Cube(G,"Gallery_Pillar",  new Vector3(11f,1.0f,89f), new Vector3(0.6f,2.0f,0.6f), CW);

            // Two spitters at the back, tuned down (the prep room makes it fair).
            var sp1 = EnemyCapsule(EN,"Spitter_01", new Vector3(7f, 0f,91f),  acidCol);
            var a1  = sp1.AddComponent<AcidZombie>();
            var sp2 = EnemyCapsule(EN,"Spitter_02", new Vector3(16f,0f,91f),  acidCol);
            var a2  = sp2.AddComponent<AcidZombie>();
            foreach (var a in new[] { a1, a2 })
            {
                a.globDirectDamage   = 8f;    // was 10
                a.spitCooldown       = 3.5f;  // was 2.5 (fires less often)
                a.poolDamagePerSecond = 5f;   // was 7
            }

            // Plus a mix of melee/rush enemies for a fuller fight.
            var gz1 = EnemyCapsule(EN,"Zombie_Gallery_A", new Vector3(6f, 0f,87f), CZO).AddComponent<RegularZombie>();
            var gz2 = EnemyCapsule(EN,"Zombie_Gallery_B", new Vector3(17f,0f,87f), CZO).AddComponent<RegularZombie>();
            var gz3 = EnemyCapsule(EN,"Zombie_Gallery_C", new Vector3(11f,0f,88f), CZO).AddComponent<RegularZombie>();
            var gExp = EnemyCapsule(EN,"Exploder_Gallery", new Vector3(13f,0f,90f), CRU).AddComponent<ExplodingRusher>();
            gExp.moveSpeed = 4.5f; gExp.explosionDamage = 40f;

            // Reward ammo deeper in the room.
            Pickup(PK,"GunpowderA_Pickup", new Vector3(6f,0.14f,91f),  new Color(0.45f,0.40f,0.35f), ItemKind.GunpowderA, "Gunpowder A", 1);
            Pickup(PK,"GunpowderB_Pickup", new Vector3(18f,0.14f,91f), new Color(0.35f,0.30f,0.28f), ItemKind.GunpowderB, "Gunpowder B", 1);
            Pickup(PK,"HealthKit_Combat",  new Vector3(11f,0.14f,92f), new Color(0.85f,0.10f,0.10f), ItemKind.HealthKit, "Health Kit", 1);

            // Exit door — locked until the spitters are cleared.
            var exitDoor = Door(G,"GalleryExitDoor",
                new Vector3(10.25f, DH*0.5f, z2), new Vector3(DW, DH, WT*1.5f), CD);
            var esd = exitDoor.AddComponent<SimpleDoor>();
            esd.startsLocked = true; esd.openOnUnlock = true; esd.openAngle = 90f;

            var mgr = Child(P,"ShooterSectionManager").gameObject.AddComponent<ShooterSectionManager>();
            mgr.enemies  = new EnemyBase[] { a1, a2, gz1, gz2, gz3, gExp };
            mgr.exitDoor = esd;

            // Exit hall — leads onward to the supply room.
            BuildCorridor(G,"GalleryExitHall", 9.5f,11f, 93f,97f, h, gWall);

            // Lighting — both halves are lit (it's an action room).
            PointLight(G,"Gallery_Light_Prep",   new Vector3(11f,3f,82.5f), new Color(0.9f,0.88f,0.75f), 12f, 1.5f);
            PointLight(G,"Gallery_Light_Combat", new Vector3(11f,3f,89f),   new Color(0.9f,0.85f,0.7f),  13f, 1.3f);
        }

        // Small pickup helper — a colored cube with a PickupItem.
        static void Pickup(Transform parent, string name, Vector3 pos, Color col,
                           ItemKind kind, string display, int amount)
        {
            var go = SmallCube(parent, name, pos, new Vector3(0.2f,0.14f,0.18f), col);
            var pi = go.AddComponent<PickupItem>();
            pi.itemKind = kind; pi.displayName = display; pi.amount = amount;
        }

        // Loads a texture from the project and puts it on the object's material.
        static void ApplyTexture(GameObject go, string assetPath)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend == null) return;
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (sh == null) return;
            var m   = new Material(sh);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex != null)
            {
                m.mainTexture = tex;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                m.color = Color.white;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            }
            else
            {
                Debug.LogWarning($"[DemoBuilder] Texture not found at {assetPath} — using flat color.");
                var c = new Color(0.52f, 0.44f, 0.30f);
                m.color = c; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            }
            rend.sharedMaterial = m;
        }

        // ════════════════════════════════════════════════════════════════════
        // SECRET SUPPLY ROOM   x[-12,-4]  z[-2.5,2.5]  — opened by the hidden keycard
        // ════════════════════════════════════════════════════════════════════
        static void BuildSecretSupplyRoom()
        {
            var P  = Section("Level_SecretSupply");
            var G  = Child(P, "Geometry");
            var PK = Child(P, "Secret_Pickups");

            Color wall = new Color(0.20f,0.22f,0.18f);
            float x1=-12, x2=-4, z1=-2.5f, z2=2.5f, h=3f;

            Floor  (G,"Secret_Floor",   x1,x2,z1,z2);
            Ceiling(G,"Secret_Ceiling", x1,x2,z1,z2,h);
            WallX(G,"Secret_Wall_S", z1, x1,x2, h, NaN, wall);
            WallX(G,"Secret_Wall_N", z2, x1,x2, h, NaN, wall);
            WallZ(G,"Secret_Wall_W", x1, z1,z2, h, NaN, wall);
            WallZ(G,"Secret_Wall_E", x2, z1,z2, h, 0f,  wall); // shared with start room (door @ z=0)

            // Keycard-locked sliding door (slides up out of the way).
            var door = Door(P,"SecretSupplyDoor",
                new Vector3(-4f, DH*0.5f, 0f), new Vector3(WT*1.5f, DH, DW), CD);
            var sd = door.AddComponent<SimpleDoor>();
            sd.startsLocked = true; sd.openOnUnlock = true;
            sd.moveType = SimpleDoor.MoveType.Slide; sd.slideOffset = new Vector3(0f, DH, 0f);

            // Keycard reader on the START-ROOM side (swipe the hidden Level-2 card here).
            var reader = Cube(P,"SecretKeycardReader",
                new Vector3(-3.78f, 1.2f, -0.95f), new Vector3(0.12f,0.3f,0.22f), CKP);
            var kr = reader.AddComponent<KeycardReader>();
            kr.requiredAccessLevel = 2;
            kr.linkedDoor = sd;

            // Reward stash (placeholders).
            Pickup(PK,"Secret_Ammo",       new Vector3(-6f,0.14f,1.5f),  CAM,                          ItemKind.Ammo9mm,    "9mm Ammo",    15);
            Pickup(PK,"Secret_HealthKit",  new Vector3(-7f,0.14f,1.5f),  new Color(0.85f,0.10f,0.10f), ItemKind.HealthKit,  "Health Kit",   1);
            Pickup(PK,"Secret_Battery",    new Vector3(-8f,0.14f,1.5f),  new Color(0.10f,0.60f,0.60f), ItemKind.Battery,    "Battery",      2);
            Pickup(PK,"Secret_Fuel",       new Vector3(-9f,0.14f,1.5f),  new Color(0.80f,0.50f,0.10f), ItemKind.Fuel,       "Fuel",         2);
            Pickup(PK,"Secret_Coolant",    new Vector3(-10f,0.14f,1.5f), new Color(0.40f,0.70f,0.90f), ItemKind.Coolant,    "Coolant",      1);
            Pickup(PK,"Secret_GunpowderA", new Vector3(-6f,0.14f,-1.5f), new Color(0.45f,0.40f,0.35f), ItemKind.GunpowderA, "Gunpowder A",  1);
            Pickup(PK,"Secret_GunpowderB", new Vector3(-7f,0.14f,-1.5f), new Color(0.35f,0.30f,0.28f), ItemKind.GunpowderB, "Gunpowder B",  1);
            Pickup(PK,"Secret_Silencer",   new Vector3(-9f,0.14f,-1.5f), new Color(0.25f,0.25f,0.28f), ItemKind.Silencer,   "Silencer",     1);
            Pickup(PK,"Secret_Grenade",    new Vector3(-10f,0.14f,-1.5f),new Color(0.30f,0.40f,0.25f), ItemKind.Grenade,    "Grenade",      1);

            PointLight(G,"Secret_Light", new Vector3(-8f,2.6f,0f), new Color(0.9f,0.85f,0.6f), 10f, 1.5f);
        }

        // ════════════════════════════════════════════════════════════════════
        // SECTION 9 — MILITARY SUPPLY ROOM   x[4,20]  z[97,109]  h=3.5
        // ════════════════════════════════════════════════════════════════════
        static void BuildSupplyRoom()
        {
            var P  = Section("Level_SupplyRoom");
            var G  = Child(P, "Geometry");
            var PK = Child(P, "Supply_Pickups");

            Color wall = new Color(0.22f,0.24f,0.20f);
            float x1=4, x2=20, z1=97, z2=109, h=3.5f;

            Floor  (G,"Supply_Floor",   x1,x2,z1,z2);
            Ceiling(G,"Supply_Ceiling", x1,x2,z1,z2,h);
            WallX(G,"Supply_Wall_S", z1, x1,x2, h, 10.25f, wall); // from the gallery exit hall
            WallX(G,"Supply_Wall_N", z2, x1,x2, h, 10.25f, wall); // onward to the jetpack section
            WallZ(G,"Supply_Wall_W", x1, z1,z2, h, NaN, wall);
            WallZ(G,"Supply_Wall_E", x2, z1,z2, h, NaN, wall);

            // (The store/terminal is now in the gallery prep room, BEFORE the fight.)
            // This room is a quiet supply cache + waypoint to the jetpack section.
            SmallCube(G,"SupplyRoom_Sign", new Vector3(10.25f,2.7f,97.3f),
                new Vector3(1.6f,0.4f,0.1f), new Color(0.6f,0.7f,0.3f));

            // A few loose supplies on the shelf.
            var fz = SmallCube(PK,"Fuel_Supply", new Vector3(6f,0.5f,106f),
                new Vector3(0.16f,0.20f,0.14f), new Color(0.80f,0.50f,0.10f));
            var piFz = fz.AddComponent<PickupItem>();
            piFz.itemKind = ItemKind.Fuel; piFz.displayName = "Fuel"; piFz.amount = 2;

            var hkS = SmallCube(PK,"HealthKit_Supply", new Vector3(7.5f,0.5f,106f),
                new Vector3(0.22f,0.10f,0.16f), new Color(0.85f,0.10f,0.10f));
            var piHkS = hkS.AddComponent<PickupItem>();
            piHkS.itemKind = ItemKind.HealthKit; piHkS.displayName = "Health Kit"; piHkS.amount = 1;

            var abS = SmallCube(PK,"AmmoBox_Supply", new Vector3(9f,0.5f,106f),
                new Vector3(0.22f,0.14f,0.16f), new Color(0.70f,0.60f,0.10f));
            var piAbS = abS.AddComponent<PickupItem>();
            piAbS.itemKind = ItemKind.AmmoBox9mm; piAbS.displayName = "9mm Ammo Box"; piAbS.amount = 1;

            PointLight(G,"Supply_Light", new Vector3(12f,3f,103f),
                new Color(0.85f,0.85f,0.70f), 15f, 1.6f);
        }

        // ════════════════════════════════════════════════════════════════════
        // SECTION 10 — JETPACK SHOWCASE   x[2,22]  z[109,127]  h=10 (tall)
        // Route A: jetpack up the platforms.  Route B: a ground vent to the top ledge.
        // ════════════════════════════════════════════════════════════════════
        static void BuildJetpackSection()
        {
            var P   = Section("Level_JetpackSection");
            var G   = Child(P, "Geometry");
            var PK  = Child(P, "Jetpack_Pickups");

            Color wall = new Color(0.18f,0.20f,0.24f);
            Color plat = new Color(0.30f,0.32f,0.36f);
            float x1=2, x2=22, z1=109, z2=127, h=10f;

            Floor  (G,"Jet_Floor",   x1,x2,z1,z2);
            Ceiling(G,"Jet_Ceiling", x1,x2,z1,z2,h);
            WallX(G,"Jet_Wall_S", z1, x1,x2, h, 10.25f, wall); // entrance from supply room
            WallX(G,"Jet_Wall_N", z2, x1,x2, h, NaN, wall);
            WallZ(G,"Jet_Wall_W", x1, z1,z2, h, NaN, wall);
            WallZ(G,"Jet_Wall_E", x2, z1,z2, h, NaN, wall);

            // Ascending platforms (forgiving — a showcase, not a platformer).
            Cube(G,"Platform_1", new Vector3(6f, 2.0f,113f), new Vector3(3f,0.5f,3f), plat);
            Cube(G,"Platform_2", new Vector3(14f,3.2f,115f), new Vector3(3f,0.5f,3f), plat);
            Cube(G,"Platform_3", new Vector3(9f, 4.6f,118f), new Vector3(3f,0.5f,3f), plat);
            Cube(G,"Platform_4", new Vector3(15f,6.0f,121f), new Vector3(3f,0.5f,3f), plat);
            Cube(G,"Platform_Ledge", new Vector3(11f,7.2f,125f), new Vector3(6f,0.5f,3.5f),
                new Color(0.35f,0.40f,0.35f));

            // Fuel pickups — lots, on the ground and on the platforms.
            void FuelAt(string n, Vector3 p)
            {
                var f = SmallCube(PK, n, p, new Vector3(0.16f,0.22f,0.14f), new Color(0.95f,0.55f,0.10f));
                var pi = f.AddComponent<PickupItem>();
                pi.itemKind = ItemKind.Fuel; pi.displayName = "Fuel"; pi.amount = 1;
            }
            FuelAt("Fuel_Ground_A", new Vector3(8f, 0.2f,111f));
            FuelAt("Fuel_Ground_B", new Vector3(12f,0.2f,111f));
            FuelAt("Fuel_Ground_C", new Vector3(10f,0.2f,112.5f));
            FuelAt("Fuel_Plat_1",   new Vector3(6f, 2.45f,113f));
            FuelAt("Fuel_Plat_2",   new Vector3(14f,3.65f,115f));
            FuelAt("Fuel_Plat_3",   new Vector3(9f, 5.05f,118f));
            FuelAt("Fuel_Plat_4",   new Vector3(15f,6.45f,121f));

            // ── Route B — a ground-level CRAWL SPACE (no jetpack needed) that ends the demo.
            // A low maintenance tunnel walled off along the west side; crouch through it to the
            // exit at the far end. Enter at the south (z109–111 is open), then crouch north. ──
            Cube(G,"JetCrawl_InnerWall", new Vector3(4.5f, h*0.5f, 117.5f),
                new Vector3(WT, h, 13f), wall);                                  // separates crawl from room
            Cube(G,"JetCrawl_Ceiling", new Vector3(3.25f, 1.4f, 117.5f),
                new Vector3(2.5f, 0.25f, 13f), new Color(0.16f,0.18f,0.22f));    // low ceiling → crouch
            MakeCrouchZone(P, "CrouchZone_JetCrawl",
                new Vector3(3.25f, 1.0f, 117.5f), new Vector3(2.5f, 2.5f, 13f));
            SmallCube(G,"Jet_CrawlSign", new Vector3(5f,1.6f,110.6f),
                new Vector3(0.1f,0.4f,1.0f), new Color(0.7f,0.7f,0.2f));

            // Demo end at the far end of the crawl (ground-level alternative exit).
            var crawlEnd = Spawn("DemoEndTrigger_Crawl");
            crawlEnd.transform.SetParent(P);
            crawlEnd.transform.position = new Vector3(3.25f, 0.8f, 123f);
            var cbc = crawlEnd.AddComponent<BoxCollider>();
            cbc.size = new Vector3(2.2f, 1.6f, 1.6f); cbc.isTrigger = true;
            crawlEnd.AddComponent<DemoEndTrigger>();

            // Demo end at the top ledge (the jetpack route).
            var endGO = Spawn("DemoEndTrigger");
            endGO.transform.SetParent(P);
            endGO.transform.position = new Vector3(11f, 8.0f, 125f);
            var bc = endGO.AddComponent<BoxCollider>();
            bc.size = new Vector3(5f, 2f, 3f); bc.isTrigger = true;
            endGO.AddComponent<DemoEndTrigger>();

            PointLight(G,"Jet_Light_Low",  new Vector3(11f,3f,114f), new Color(0.8f,0.85f,0.9f), 16f, 1.2f);
            PointLight(G,"Jet_Light_High", new Vector3(11f,7.5f,124f), new Color(0.85f,0.9f,0.8f), 14f, 1.6f);
        }

        // ── Maze content helpers ────────────────────────────────────────────

        static MazeSwitch MakeMazeSwitch(Transform parent, string name, Vector3 pos, MazeSwitchManager mgr)
        {
            var go = SmallCube(parent, name, pos, new Vector3(0.3f,0.5f,0.3f), new Color(0.70f,0.10f,0.10f));
            var s  = go.AddComponent<MazeSwitch>();
            s.manager = mgr;
            return s;
        }

        static void MakeVent(Transform parent, int idx, Vector3 entrancePos, Vector3 exitPos)
        {
            var go = SmallCube(parent, $"Vent_Entrance_{idx:00}", entrancePos,
                new Vector3(1.0f,0.9f,0.35f), new Color(0.30f,0.30f,0.36f));
            var v  = go.AddComponent<VentEscape>();

            var exitGO = new GameObject($"Vent_Exit_{idx:00}");
            exitGO.transform.SetParent(parent);
            exitGO.transform.position = exitPos;
            Undo.RegisterCreatedObjectUndo(exitGO, exitGO.name);
            v.exitPoint = exitGO.transform;
        }

        static void MakeGlassFloor(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var go = Cube(parent, name, pos, size, new Color(0.42f,0.50f,0.60f));
            go.AddComponent<GlassShardFloor>(); // forces its collider to trigger in Awake
        }

        // Invisible trigger volume that forces the player to stay crouched inside it
        // (low tunnels / vents). No mesh — just a BoxCollider trigger + CrouchZone.
        static void MakeCrouchZone(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = center;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size; bc.isTrigger = true;
            go.AddComponent<CrouchZone>();
            Undo.RegisterCreatedObjectUndo(go, name);
        }

        // ════════════════════════════════════════════════════════════════════
        // PLAYER
        // ════════════════════════════════════════════════════════════════════
        static GameObject BuildPlayer()
        {
            var player = Spawn("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0, 0f, -2f);

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.38f;
            cc.center = new Vector3(0, 0.9f, 0);

            player.AddComponent<PlayerInventory>();
            player.AddComponent<GridInventoryUI>();      // Tab / I to open grid inventory
            player.AddComponent<DocumentViewerUI>();     // SCP-style document viewer
            player.AddComponent<PlayerHealth>();
            player.AddComponent<PlayerLoad>();           // inventory weight → speed/stamina penalty
            player.AddComponent<PlayerStamina>();        // sprint/axe stamina + stimulant
            var equip = player.AddComponent<PlayerEquipment>();
            player.AddComponent<PlayerWeapons>();
            player.AddComponent<RadioDetector>();
            player.AddComponent<MotionDetectorUI>();     // visual radar (shares R toggle)
            player.AddComponent<PlayerNoiseEmitter>();
            player.AddComponent<NightVisionDevice>();    // N to toggle night vision
            player.AddComponent<PlayerHiding>();         // locker hiding
            player.AddComponent<BottleThrower>();        // F to throw glass bottles (noise lure)
            player.AddComponent<PlayerGrabHandler>();    // tongue drag + mash-E break free
            player.AddComponent<CraftingSystem>();       // K to craft (silencer, grenades, ammo)
            player.AddComponent<PlayerUpgradeSystem>();  // Soviet armor (HP + inventory)
            player.AddComponent<PlayerJetpack>();        // J to fly once acquired
            player.AddComponent<PlayerWallet>();         // money from kills, spent at terminal
            player.AddComponent<DeveloperMode>();        // F1-F6 cheats
            player.AddComponent<Crosshair>();            // center dot
            player.AddComponent<PlayerHUD>();            // consolidated survival HUD

            var fps = player.AddComponent<SimpleFPSController>();

            // Starting inventory: fire axe (always in hand from the beginning)
            var startInv = player.GetComponent<PlayerInventory>();
            startInv?.AddItem(ItemKind.Axe, 1, "Fire Axe");

            // Camera child
            var camGO = Spawn("PlayerCamera");
            camGO.transform.SetParent(player.transform);
            camGO.transform.localPosition = new Vector3(0, 0.8f, 0);
            var cam = camGO.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView   = 72f;
            camGO.AddComponent<AudioListener>();

            // Interactor on camera
            var pi = camGO.AddComponent<PlayerInteractor>();
            pi.playerCamera = cam;

            fps.cameraTransform = camGO.transform;

            // Wire weapons + equip
            var pw = player.GetComponent<PlayerWeapons>();
            pw.playerCamera = cam;

            // Full-screen gas-mask overlay (Canvas UI Image).
            BuildGasMaskOverlay(equip);

            Undo.RegisterCreatedObjectUndo(player, "Player");
            return player;
        }

        // ── Gas-mask overlay: a Screen-Space Canvas with a full-screen Image ─────
        static void BuildGasMaskOverlay(PlayerEquipment equip)
        {
            Sprite sprite = LoadGasMaskSprite("Assets/Art/UI/gasm.png");

            var canvasGO = new GameObject("GasMaskOverlayCanvas");
            var canvas   = canvasGO.AddComponent<Canvas>();
            canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // above gameplay; OnGUI menus still draw on top
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();
            Undo.RegisterCreatedObjectUndo(canvasGO, "GasMaskOverlayCanvas");

            var imgGO = new GameObject("GasMaskOverlayImage");
            imgGO.transform.SetParent(canvasGO.transform, false);
            var img = imgGO.AddComponent<Image>();
            img.sprite        = sprite;
            img.raycastTarget = false;      // never block input
            img.preserveAspect = false;     // stretch to full screen
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            var controller = canvasGO.AddComponent<GasMaskOverlayController>();
            controller.overlayRoot   = imgGO;
            controller.overlayImage  = img;
            controller.gasMaskSprite = sprite;
            imgGO.SetActive(false);         // starts hidden

            if (equip != null) equip.gasMaskOverlayController = controller;

            if (sprite == null)
                Debug.LogWarning("[DemoBuilder] Gas mask sprite not found at Assets/Art/UI/gasm.png. " +
                                 "Assign one to GasMaskOverlayController.gasMaskSprite manually.");
        }

        // Ensures the PNG is imported as a Sprite (with alpha) and returns it.
        static Sprite LoadGasMaskSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null &&
                (importer.textureType != TextureImporterType.Sprite || !importer.alphaIsTransparency))
            {
                importer.textureType       = TextureImporterType.Sprite;
                importer.spriteImportMode  = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled     = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ════════════════════════════════════════════════════════════════════
        // WIRE CROSS-ROOM REFERENCES
        // ════════════════════════════════════════════════════════════════════
        static void WireReferences()
        {
            // FuseBox already wired to _doorSecurityEntry during Build.
            // GasValveManager already wired to _doorGasExit during Build.
            // Nothing extra needed — all done inline.
            Debug.Log("[DemoBuilder] Cross-room wiring complete.");
        }

        // ════════════════════════════════════════════════════════════════════
        // GEOMETRY HELPERS
        // ════════════════════════════════════════════════════════════════════

        // Mark a geometry GO as NavigationStatic so the NavMesh baker includes it.
        static void MarkNavStatic(GameObject go)
        {
            var flags = GameObjectUtility.GetStaticEditorFlags(go);
            GameObjectUtility.SetStaticEditorFlags(go,
                flags | StaticEditorFlags.NavigationStatic | StaticEditorFlags.ContributeGI);
        }

        // Wall at constant Z (runs along X axis)
        // doorAtX = float.NaN means no door
        static void WallX(Transform parent, string name, float z,
                           float x1, float x2, float wallH, float doorAtX, Color col)
        {
            bool hasDoor = !float.IsNaN(doorAtX);

            if (!hasDoor)
            {
                MarkNavStatic(Cube(parent, name,
                    new Vector3((x1+x2)*0.5f, wallH*0.5f, z),
                    new Vector3(x2-x1, wallH, WT), col));
                return;
            }

            float dL = doorAtX - DW*0.5f;
            float dR = doorAtX + DW*0.5f;

            if (dL > x1 + 0.01f)
                MarkNavStatic(Cube(parent, name+"_L",
                    new Vector3((x1+dL)*0.5f, wallH*0.5f, z),
                    new Vector3(dL-x1, wallH, WT), col));

            if (dR < x2 - 0.01f)
                MarkNavStatic(Cube(parent, name+"_R",
                    new Vector3((dR+x2)*0.5f, wallH*0.5f, z),
                    new Vector3(x2-dR, wallH, WT), col));

            if (DH < wallH - 0.05f)
                MarkNavStatic(Cube(parent, name+"_Lintel",
                    new Vector3(doorAtX, DH + (wallH-DH)*0.5f, z),
                    new Vector3(DW, wallH-DH, WT), col));
        }

        // Wall at constant X (runs along Z axis)
        static void WallZ(Transform parent, string name, float x,
                           float z1, float z2, float wallH, float doorAtZ, Color col)
        {
            bool hasDoor = !float.IsNaN(doorAtZ);

            if (!hasDoor)
            {
                MarkNavStatic(Cube(parent, name,
                    new Vector3(x, wallH*0.5f, (z1+z2)*0.5f),
                    new Vector3(WT, wallH, z2-z1), col));
                return;
            }

            float dL = doorAtZ - DW*0.5f;
            float dR = doorAtZ + DW*0.5f;

            if (dL > z1 + 0.01f)
                MarkNavStatic(Cube(parent, name+"_B",
                    new Vector3(x, wallH*0.5f, (z1+dL)*0.5f),
                    new Vector3(WT, wallH, dL-z1), col));

            if (dR < z2 - 0.01f)
                MarkNavStatic(Cube(parent, name+"_F",
                    new Vector3(x, wallH*0.5f, (dR+z2)*0.5f),
                    new Vector3(WT, wallH, z2-dR), col));

            if (DH < wallH - 0.05f)
                MarkNavStatic(Cube(parent, name+"_Lintel",
                    new Vector3(x, DH + (wallH-DH)*0.5f, doorAtZ),
                    new Vector3(WT, wallH-DH, DW), col));
        }

        static void Floor(Transform parent, string name,
                           float x1, float x2, float z1, float z2)
        {
            MarkNavStatic(Cube(parent, name,
                new Vector3((x1+x2)*0.5f, -WT*0.5f, (z1+z2)*0.5f),
                new Vector3(x2-x1+WT, WT, z2-z1+WT), CF));
        }

        static void Ceiling(Transform parent, string name,
                              float x1, float x2, float z1, float z2, float h)
        {
            MarkNavStatic(Cube(parent, name,
                new Vector3((x1+x2)*0.5f, h+WT*0.5f, (z1+z2)*0.5f),
                new Vector3(x2-x1+WT, WT, z2-z1+WT), CC));
        }

        static void BuildCorridor(Transform parent, string name,
                                   float x1, float x2, float z1, float z2, float h, Color col)
        {
            Floor  (parent, name+"_Floor",   x1, x2, z1, z2);
            Ceiling(parent, name+"_Ceiling", x1, x2, z1, z2, h);
            MarkNavStatic(Cube(parent, name+"_Wall_W",
                new Vector3(x1, h*0.5f, (z1+z2)*0.5f),
                new Vector3(WT, h, z2-z1), col));
            MarkNavStatic(Cube(parent, name+"_Wall_E",
                new Vector3(x2, h*0.5f, (z1+z2)*0.5f),
                new Vector3(WT, h, z2-z1), col));
        }

        // ════════════════════════════════════════════════════════════════════
        // OBJECT HELPERS
        // ════════════════════════════════════════════════════════════════════

        static GasValve BuildValve(Transform parent, string name, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.35f, 0.45f, 0.35f);
            SetMat(go, CV);
            Undo.RegisterCreatedObjectUndo(go, name);

            // Handle crossbar
            var bar = Cube(parent, name+"_Bar",
                pos + new Vector3(0, 0.55f, 0),
                new Vector3(0.6f, 0.06f, 0.06f),
                new Color(0.5f, 0.5f, 0.5f));

            return go.AddComponent<GasValve>();
        }

        // Builds a hiding locker: UNSCALED root (carries the component + points) with a
        // scaled visual cube as a child. The points must NOT be children of the scaled
        // cube, or their localPosition gets multiplied by the cube's scale and they end
        // up under the floor (which caused the "fell out of the map" bug).
        static void BuildLocker(Transform parent, string name, Vector3 floorPos, float yawDegrees)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = floorPos;
            root.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            Undo.RegisterCreatedObjectUndo(root, name);
            var locker = root.AddComponent<HidingLocker>();

            // Visual body (scaled). Keeps its BoxCollider for blocking + interaction raycast.
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = name + "_Body";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localRotation = Quaternion.identity;
            body.transform.localScale    = new Vector3(0.9f, 2f, 0.6f);
            SetMat(body, new Color(0.25f, 0.27f, 0.30f));
            Undo.RegisterCreatedObjectUndo(body, body.name);

            // Points are children of the UNSCALED root → localPosition == world offset.
            var hide = new GameObject("HidePoint");
            hide.transform.SetParent(root.transform);
            hide.transform.localPosition = new Vector3(0f, 0.1f, 0f);   // inside, just above floor
            Undo.RegisterCreatedObjectUndo(hide, "HidePoint");

            var exit = new GameObject("ExitPoint");
            exit.transform.SetParent(root.transform);
            exit.transform.localPosition = new Vector3(0f, 0.1f, 1.0f); // in front (local +Z)
            Undo.RegisterCreatedObjectUndo(exit, "ExitPoint");

            locker.hidePoint = hide.transform;
            locker.exitPoint = exit.transform;
        }

        static GameObject EnemyCapsule(Transform parent, string name, Vector3 pos, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position   = pos + new Vector3(0, 1f, 0);
            go.transform.localScale = new Vector3(0.65f, 1f, 0.65f);
            SetMat(go, col);
            Undo.RegisterCreatedObjectUndo(go, name);

            // Keep the CapsuleCollider from CreatePrimitive (needed for Rigidbody collision).
            // Use a Rigidbody instead of CharacterController: Unity's physics engine then
            // handles all collision against walls, boxes, and geometry automatically.
            // This is far more reliable than CC + NavMeshAgent fighting over the transform.
            var rb                       = go.AddComponent<Rigidbody>();
            rb.mass                      = 80f;
            rb.linearDamping             = 8f;   // high drag so enemy brakes immediately
            rb.angularDamping            = 10f;
            rb.useGravity                = true;
            rb.isKinematic               = false;
            rb.collisionDetectionMode    = CollisionDetectionMode.Continuous;
            rb.constraints               = RigidbodyConstraints.FreezeRotationX
                                         | RigidbodyConstraints.FreezeRotationY
                                         | RigidbodyConstraints.FreezeRotationZ;

            return go;
        }

        static GameObject Door(Transform parent, string name, Vector3 pos, Vector3 size, Color col)
        {
            var go = Cube(parent, name, pos, size, col);
            return go;
        }

        // ════════════════════════════════════════════════════════════════════
        // PRIMITIVE FACTORIES
        // ════════════════════════════════════════════════════════════════════

        static GameObject Cube(Transform parent, string name, Vector3 pos, Vector3 size, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position   = pos;
            go.transform.localScale = size;
            SetMat(go, col);
            Undo.RegisterCreatedObjectUndo(go, name);
            return go;
        }

        static GameObject Capsule(Transform parent, string name, Vector3 pos, Vector3 scale, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position   = pos;
            go.transform.localScale = scale;
            SetMat(go, col);
            Undo.RegisterCreatedObjectUndo(go, name);
            return go;
        }

        static GameObject SmallCube(Transform parent, string name, Vector3 pos, Vector3 size, Color col)
            => Cube(parent, name, pos, size, col);

        static Transform Section(string name)
        {
            var go = Spawn(name);
            return go.transform;
        }

        static GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, name);
            return go;
        }

        static Transform Child(GameObject parent, string name)
        {
            var go = Spawn(name);
            go.transform.SetParent(parent.transform);
            return go.transform;
        }

        static Transform Child(Transform parent, string name)
        {
            var go = Spawn(name);
            go.transform.SetParent(parent);
            return go.transform;
        }

        // ════════════════════════════════════════════════════════════════════
        // MATERIAL / LIGHT
        // ════════════════════════════════════════════════════════════════════

        static void SetMat(GameObject go, Color col)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            var sh = Shader.Find("Universal Render Pipeline/Lit")
                  ?? Shader.Find("Standard");
            if (sh == null) return;
            var m = new Material(sh);
            m.color = col;
            m.SetColor("_BaseColor", col);  // URP
            r.sharedMaterial = m;
        }

        // Sets scene-wide ambient to near-black (horror darkness).
        // Called before EnsureLight so the scene is dark except where point lights exist.
        static void SetSceneAmbience()
        {
            RenderSettings.ambientMode  = UnityEngine.Rendering.AmbientMode.Flat;
            // Visible baseline everywhere — ONLY the maze goes dark, via MazeDarknessZone.
            RenderSettings.ambientLight = new Color(0.10f, 0.10f, 0.11f);
            RenderSettings.skybox = null;
        }

        // Ensures the scene is DARK (point lights light individual rooms; everything else,
        // especially the maze, must be near-black so night vision is required).
        //
        // The usual culprit for "the maze isn't pitch dark" is a leftover bright
        // "Directional Light" from the default scene — it's not a Level_ object, so the
        // cleanup doesn't remove it, and it washes the whole map. So here we DIM every
        // directional light down to a faint moonlight; if there are none, we add one.
        static void EnsureLight()
        {
            bool foundDirectional = false;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l == null || l.type != LightType.Directional) continue;
                foundDirectional = true;
                l.intensity = 0.04f;                              // barely visible
                l.color     = new Color(0.55f, 0.62f, 0.78f);     // cold blue-white
                l.shadows   = LightShadows.Soft;                  // enclosed rooms stay dark
            }
            if (foundDirectional) return;

            var lGO = new GameObject("Moonlight");
            var lt  = lGO.AddComponent<Light>();
            lt.type      = LightType.Directional;
            lt.intensity = 0.04f;
            lt.color     = new Color(0.55f, 0.62f, 0.78f);
            lt.shadows   = LightShadows.Soft;
            lGO.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            Undo.RegisterCreatedObjectUndo(lGO, "Moonlight");
        }

        // Adds a point light at pos. Used by room builders to place local lighting.
        static Light PointLight(Transform parent, string name, Vector3 pos,
                                 Color col, float range, float intensity)
        {
            var go = Spawn(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var lt = go.AddComponent<Light>();
            lt.type      = LightType.Point;
            lt.color     = col;
            lt.range     = range;
            lt.intensity = intensity;
            lt.shadows   = LightShadows.Soft;
            return lt;
        }
    }
}
#endif
