using UnityEngine;

// Manages player weapons. 1 = Axe, 2 = Pistol, 3 = Shotgun (if owned).
// Axe has a LIGHT attack (LMB) and a HEAVY attack (RMB). Firearms use LMB.
// Raycast-based — no animation needed.
//
// INSPECTOR SETUP:
//   - Assign playerCamera (or leave null for auto-detect).
//   - Stats are configurable per weapon/attack.
//   - Optional weapon visual GameObjects.
namespace SurvivalHorrorDemo
{
    public class PlayerWeapons : MonoBehaviour
    {
        public enum WeaponType { None, Axe, Pistol, Shotgun, GrenadeLauncher }

        [Header("References")]
        public Camera playerCamera;

        [Header("Current Weapon")]
        public WeaponType currentWeapon = WeaponType.Axe;
        [Tooltip("Holster / draw toggle. While holstered (Unarmed) clicking does nothing.")]
        public KeyCode holsterKey = KeyCode.Q;

        // Remembers what to re-draw when you un-holster.
        WeaponType _lastArmed = WeaponType.Axe;

        [Header("Axe — Light attack (LMB)")]
        public float lightAxeDamage      = 25f;
        public float lightAxeRange       = 2.1f;
        public float lightAxeCooldown    = 0.45f;
        public float lightAxeStaminaCost = 12f;
        public float lightAxeNoiseRadius = 7f;

        [Header("Axe — Heavy attack (RMB)")]
        public float heavyAxeDamage      = 55f;
        public float heavyAxeRange       = 2.4f;
        public float heavyAxeCooldown    = 1.1f;
        public float heavyAxeStaminaCost = 28f;
        public float heavyAxeNoiseRadius = 12f;

        [Header("Pistol Settings")]
        public float pistolDamage   = 45f;
        public float pistolRange    = 50f;
        public float pistolCooldown = 0.4f;
        [Tooltip("Rounds per magazine. Reserve ammo ÷ this = number of mags.")]
        public int   pistolMagSize  = 12;
        public KeyCode reloadKey    = KeyCode.R;

        [Header("Silencer (craft Silencer + Pistol)")]
        [Tooltip("Silenced shots before the suppressor wears out and the pistol is loud again.")]
        public int silencerMaxShots = 5;

        [Header("Developer")]
        [Tooltip("Developer mode: never consume ammo/shells/grenades.")]
        public bool infiniteAmmo = false;

        [Header("Grenade Launcher (key 4 to equip; press 4 again to cycle grenade type)")]
        public float grenadeLaunchForce = 14f;
        public float grenadeUpBias      = 3f;
        public float grenadeCooldown    = 1.0f;
        [Tooltip("Grenades the launcher holds before you must reload (R) — single-shot by default.")]
        public int   glMagSize          = 1;

        // Runtime: silencer + grenade state
        int         _silencerShots;                    // remaining silenced shots (0 = none)
        GrenadeKind _currentGrenade = GrenadeKind.Standard; // SELECTED type (what reload loads)
        int         _shotgunMag      = 0;              // shells currently loaded
        int         _glMag           = 0;              // grenades currently loaded
        GrenadeKind _glLoadedType    = GrenadeKind.Standard; // type currently chambered

        [Header("Shotgun Settings (optional)")]
        [Tooltip("Damage PER PELLET (total = damagePerPellet × pellets).")]
        public float shotgunDamage   = 15f;
        public float shotgunRange    = 25f;
        public float shotgunCooldown = 0.9f;
        public int   shotgunPellets        = 8;
        public float shotgunSpreadDegrees  = 6f;
        public float shotgunNoiseRadius    = 35f;
        [Tooltip("Shells the shotgun holds before you must reload (R) from reserve shells.")]
        public int   shotgunMagSize        = 6;

        [Header("Optional Weapon Visuals (child GameObjects)")]
        public GameObject axeVisual;
        public GameObject pistolVisual;
        public GameObject shotgunVisual;

        [Header("HUD")]
        [Tooltip("If a PlayerHUD is present it turns this off so the HUD isn't drawn twice.")]
        public bool showLegacyHud = true;

        // Runtime
        PlayerInventory    _inv;
        PlayerNoiseEmitter _noise;
        PlayerStamina      _stamina;
        float _cooldownTimer = 0f;
        int   _pistolMag     = 0;  // rounds currently in the pistol magazine

        void Awake()
        {
            _inv     = GetComponent<PlayerInventory>()    ?? GetComponentInParent<PlayerInventory>();
            _noise   = GetComponent<PlayerNoiseEmitter>() ?? GetComponentInParent<PlayerNoiseEmitter>();
            _stamina = GetComponent<PlayerStamina>()      ?? GetComponentInParent<PlayerStamina>();

            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera == null) playerCamera = Camera.main;

            UpdateVisuals();
        }

        void Update()
        {
            _cooldownTimer -= Time.deltaTime;

            if (Input.GetKeyDown(KeyCode.Alpha1)) SwitchTo(WeaponType.Axe);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SwitchTo(WeaponType.Pistol);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SwitchTo(WeaponType.Shotgun);
            // Key 4: equip the launcher; press again while equipped to cycle grenade type.
            if (Input.GetKeyDown(KeyCode.Alpha4))
            {
                if (currentWeapon != WeaponType.GrenadeLauncher) SwitchTo(WeaponType.GrenadeLauncher);
                else CycleGrenade();
            }

            // Holster / draw: put the weapon away (Unarmed) so clicks don't attack.
            if (Input.GetKeyDown(holsterKey))
            {
                if (currentWeapon != WeaponType.None)
                {
                    _lastArmed = currentWeapon;
                    SwitchTo(WeaponType.None);
                    SimpleTextUI.Instance?.ShowMessage("You lower your weapon.", 1.5f);
                }
                else
                {
                    SwitchTo(_lastArmed);
                    SimpleTextUI.Instance?.ShowMessage($"You ready your {GetWeaponDisplayName()}.", 1.5f);
                }
            }

            if (Input.GetKeyDown(reloadKey)) Reload();

            if (_cooldownTimer > 0f) return;

            // Unarmed → clicks do nothing (no attack, no message).
            if (currentWeapon == WeaponType.None) return;

            if (Input.GetMouseButtonDown(0)) PrimaryAttack();    // light axe / fire
            else if (Input.GetMouseButtonDown(1)) SecondaryAttack(); // heavy axe
        }

        void SwitchTo(WeaponType type)
        {
            if (type == WeaponType.Pistol && (_inv == null || !_inv.HasItem(ItemKind.Pistol)))
            {
                SimpleTextUI.Instance?.ShowMessage("You don't have a pistol.", 2f);
                return;
            }
            if (type == WeaponType.Shotgun && (_inv == null || !_inv.HasItem(ItemKind.Shotgun)))
            {
                SimpleTextUI.Instance?.ShowMessage("You don't have a shotgun.", 2f);
                return;
            }
            if (type == WeaponType.GrenadeLauncher && (_inv == null || !_inv.HasItem(ItemKind.GrenadeLauncher)))
            {
                SimpleTextUI.Instance?.ShowMessage("You don't have a grenade launcher.", 2f);
                return;
            }
            currentWeapon = type;
            UpdateVisuals();
            Debug.Log($"[Weapons] Switched to {type}.");
        }

        // ── Attacks ─────────────────────────────────────────────────────────

        void PrimaryAttack()
        {
            switch (currentWeapon)
            {
                case WeaponType.Axe:     AxeAttack(false); break;
                case WeaponType.Pistol:  PistolFire(); break;
                case WeaponType.Shotgun: ShotgunFire(); break;
                case WeaponType.GrenadeLauncher: FireGrenade(); break;
                default: break; // Unarmed — do nothing
            }
        }

        void SecondaryAttack()
        {
            // Heavy attack is axe-only
            if (currentWeapon == WeaponType.Axe) AxeAttack(true);
        }

        void AxeAttack(bool heavy)
        {
            float dmg   = heavy ? heavyAxeDamage      : lightAxeDamage;
            float range = heavy ? heavyAxeRange       : lightAxeRange;
            float cd    = heavy ? heavyAxeCooldown    : lightAxeCooldown;
            float cost  = heavy ? heavyAxeStaminaCost : lightAxeStaminaCost;
            float noise = heavy ? heavyAxeNoiseRadius : lightAxeNoiseRadius;

            // Stamina gate
            if (_stamina != null && !_stamina.CanUseStamina(cost))
            {
                SimpleTextUI.Instance?.ShowMessage("Not enough stamina.", 1.5f);
                Debug.Log("[Weapons] Not enough stamina.");
                return;
            }
            _stamina?.UseStamina(cost);

            _cooldownTimer = cd;
            if (_noise != null) _noise.EmitNoise(noise); // heavy is louder
            Debug.Log($"[Weapons] Axe {(heavy ? "HEAVY" : "light")} swing.");

            if (playerCamera == null) return;
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, range))
            {
                // Hits enemies AND BreakableBarricade (both implement IDamageable)
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                target?.TakeDamage(dmg, hit.point, gameObject);
            }
        }

        void FirearmAttack(ItemKind ammoKind, float dmg, float range, float cd)
        {
            if (_inv == null || !_inv.HasItem(ammoKind))
            {
                SimpleTextUI.Instance?.ShowMessage("No ammo.", 2f);
                return;
            }

            _inv.ConsumeItem(ammoKind, 1);
            _cooldownTimer = cd;
            _noise?.EmitGunNoise(); // firearms are loud — no stamina cost
            Debug.Log($"[Weapons] {currentWeapon} fired.");
            RaycastDamage(dmg, range);
        }

        // ── Pistol with magazine + reload ───────────────────────────────────

        void PistolFire()
        {
            if (_pistolMag <= 0 && !infiniteAmmo)
            {
                SimpleTextUI.Instance?.ShowMessage("Magazine empty — press R to reload.", 2f);
                return;
            }
            if (!infiniteAmmo) _pistolMag--;
            _cooldownTimer = pistolCooldown;

            // Silencer: silent shots until the suppressor wears out, then it's loud again.
            if (_silencerShots > 0)
            {
                _silencerShots--;
                if (_silencerShots <= 0)
                    SimpleTextUI.Instance?.ShowMessage("The silencer is spent — your pistol is loud again.", 2.5f);
            }
            else
            {
                _noise?.EmitGunNoise(); // unsilenced = loud
            }

            Debug.Log($"[Weapons] Pistol fired. Mag: {_pistolMag}/{pistolMagSize}  Silenced shots left: {_silencerShots}");
            RaycastDamage(pistolDamage, pistolRange);
        }

        // ── Silencer (attached via crafting: Silencer + Pistol) ─────────────

        public void AttachSilencer()
        {
            _silencerShots = silencerMaxShots;
            SimpleTextUI.Instance?.ShowMessage(
                $"Silencer attached. {silencerMaxShots} quiet shots before it wears out.", 3f);
            Debug.Log("[Weapons] Silencer attached.");
        }

        public bool SilencerAttached => _silencerShots > 0;

        // ── Grenade launcher ────────────────────────────────────────────────

        void CycleGrenade()
        {
            _currentGrenade = (GrenadeKind)(((int)_currentGrenade + 1) % 3);
            int have = _inv != null ? _inv.CountItem(GrenadeItemFor(_currentGrenade)) : 0;
            SimpleTextUI.Instance?.ShowMessage($"Loaded: {_currentGrenade} grenade  (x{have})", 2f);
        }

        static ItemKind GrenadeItemFor(GrenadeKind k) => k switch
        {
            GrenadeKind.Standard => ItemKind.Grenade,
            GrenadeKind.Freeze   => ItemKind.FreezeGrenade,
            GrenadeKind.Fire     => ItemKind.FireGrenade,
            _                    => ItemKind.Grenade,
        };

        void FireGrenade()
        {
            if (_glMag <= 0 && !infiniteAmmo)
            {
                SimpleTextUI.Instance?.ShowMessage("Launcher empty — press R to load a grenade.", 2f);
                return;
            }
            // Fire the CHAMBERED type (dev infinite-ammo fires the selected type directly).
            GrenadeKind kindToFire = infiniteAmmo ? _currentGrenade : _glLoadedType;
            if (!infiniteAmmo) _glMag--;
            _cooldownTimer = grenadeCooldown;
            _noise?.EmitNoise(12f); // the launch thunk

            if (playerCamera == null) return;

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = $"Grenade_{kindToFire}";
            go.transform.position   = playerCamera.transform.position + playerCamera.transform.forward * 0.6f;
            go.transform.localScale = Vector3.one * 0.25f;
            TintGrenade(go, kindToFire);

            // Don't collide with the player.
            var gcol = go.GetComponent<Collider>();
            var cc   = GetComponent<CharacterController>() ?? GetComponentInParent<CharacterController>();
            if (gcol != null && cc != null) Physics.IgnoreCollision(gcol, cc);

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.6f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = playerCamera.transform.forward * grenadeLaunchForce + Vector3.up * grenadeUpBias;

            var gp = go.AddComponent<GrenadeProjectile>();
            gp.kind = kindToFire;
            Debug.Log($"[Weapons] Launched {kindToFire} grenade. Loaded: {_glMag}/{glMagSize}");
        }

        static void TintGrenade(GameObject go, GrenadeKind k)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend == null) return;
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (sh == null) return;
            Color c = k switch
            {
                GrenadeKind.Freeze => new Color(0.5f, 0.8f, 1f),
                GrenadeKind.Fire   => new Color(1f, 0.45f, 0.1f),
                _                  => new Color(0.3f, 0.4f, 0.25f),
            };
            var m = new Material(sh);
            m.color = c; m.SetColor("_BaseColor", c);
            rend.sharedMaterial = m;
        }

        // R reload — pulls reserve 9mm from the inventory into the magazine.
        void ReloadPistol()
        {
            if (_inv == null || !_inv.HasItem(ItemKind.Pistol)) return; // no pistol = nothing to do

            int need = pistolMagSize - _pistolMag;
            if (need <= 0) { SimpleTextUI.Instance?.ShowMessage("Magazine full.", 1.5f); return; }

            int reserve = _inv.CountItem(ItemKind.Ammo9mm);
            if (reserve <= 0) { SimpleTextUI.Instance?.ShowMessage("No 9mm ammo to reload.", 2f); return; }

            int take = Mathf.Min(need, reserve);
            _inv.ConsumeItem(ItemKind.Ammo9mm, take);
            _pistolMag += take;
            SimpleTextUI.Instance?.ShowMessage($"Reloaded.  {_pistolMag} / {pistolMagSize}", 2f);
            Debug.Log($"[Weapons] Reloaded pistol. Mag: {_pistolMag}, reserve: {_inv.CountItem(ItemKind.Ammo9mm)}");
        }

        // Reloads whatever weapon is currently equipped (R).
        void Reload()
        {
            switch (currentWeapon)
            {
                case WeaponType.Pistol:          ReloadPistol();          break;
                case WeaponType.Shotgun:         ReloadShotgun();         break;
                case WeaponType.GrenadeLauncher: ReloadGrenadeLauncher(); break;
            }
        }

        void ReloadShotgun()
        {
            if (_inv == null || !_inv.HasItem(ItemKind.Shotgun)) return;
            int need = shotgunMagSize - _shotgunMag;
            if (need <= 0) { SimpleTextUI.Instance?.ShowMessage("Shotgun is full.", 1.5f); return; }
            int reserve = _inv.CountItem(ItemKind.ShotgunShells);
            if (reserve <= 0) { SimpleTextUI.Instance?.ShowMessage("No shells to reload.", 2f); return; }
            int take = Mathf.Min(need, reserve);
            _inv.ConsumeItem(ItemKind.ShotgunShells, take);
            _shotgunMag += take;
            SimpleTextUI.Instance?.ShowMessage($"Shotgun loaded.  {_shotgunMag} / {shotgunMagSize}", 2f);
        }

        void ReloadGrenadeLauncher()
        {
            if (_inv == null || !_inv.HasItem(ItemKind.GrenadeLauncher)) return;

            // Must fire the chambered grenade(s) before loading a DIFFERENT type.
            if (_glMag > 0 && _glLoadedType != _currentGrenade)
            {
                SimpleTextUI.Instance?.ShowMessage(
                    $"A {_glLoadedType} grenade is already loaded — fire it first.", 2.5f);
                return;
            }
            int need = glMagSize - _glMag;
            if (need <= 0) { SimpleTextUI.Instance?.ShowMessage("Launcher is loaded.", 1.5f); return; }

            ItemKind kind = GrenadeItemFor(_currentGrenade);
            int reserve = _inv.CountItem(kind);
            if (reserve <= 0) { SimpleTextUI.Instance?.ShowMessage($"No {_currentGrenade} grenades to load.", 2f); return; }

            int take = Mathf.Min(need, reserve);
            _inv.ConsumeItem(kind, take);
            _glMag += take;
            _glLoadedType = _currentGrenade;
            SimpleTextUI.Instance?.ShowMessage($"Loaded {_glLoadedType} grenade.  {_glMag} / {glMagSize}", 2f);
        }

        // ── Shotgun: multiple raycast pellets with spread ───────────────────

        void ShotgunFire()
        {
            if (_shotgunMag <= 0 && !infiniteAmmo)
            {
                SimpleTextUI.Instance?.ShowMessage("Shotgun empty — press R to reload.", 2f);
                return;
            }

            if (!infiniteAmmo) _shotgunMag--;
            _cooldownTimer = shotgunCooldown;
            // Loud — emit directly so we get the bigger shotgun radius (not the pistol's).
            NoiseEventSystem.Emit(transform.position, shotgunNoiseRadius, NoiseType.Gunshot, gameObject);
            Debug.Log($"[Weapons] Shotgun fired {shotgunPellets} pellets.");

            if (playerCamera == null) return;
            Vector3 origin  = playerCamera.transform.position;
            Vector3 forward = playerCamera.transform.forward;
            for (int i = 0; i < shotgunPellets; i++)
            {
                Quaternion spread = Quaternion.Euler(
                    Random.Range(-shotgunSpreadDegrees, shotgunSpreadDegrees),
                    Random.Range(-shotgunSpreadDegrees, shotgunSpreadDegrees), 0f);
                Vector3 dir = spread * forward;
                if (Physics.Raycast(origin, dir, out RaycastHit hit, shotgunRange))
                {
                    IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                    target?.TakeDamage(shotgunDamage, hit.point, gameObject);
                }
            }
        }

        void RaycastDamage(float dmg, float range)
        {
            if (playerCamera == null) return;
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, range))
            {
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                target?.TakeDamage(dmg, hit.point, gameObject);
            }
        }

        // ── HUD helpers (read by PlayerHUD) ─────────────────────────────────

        public string GetWeaponDisplayName() => currentWeapon switch
        {
            WeaponType.Axe             => "Axe",
            WeaponType.Pistol          => SilencerAttached ? "Pistol (Silenced)" : "Pistol",
            WeaponType.Shotgun         => "Shotgun",
            WeaponType.GrenadeLauncher => "Grenade Launcher",
            _                          => "Unarmed",
        };

        // Returns -1 for melee (HUD shows "--").
        public int GetCurrentAmmo() => currentWeapon switch
        {
            WeaponType.Pistol          => _pistolMag,
            WeaponType.Shotgun         => _shotgunMag,
            WeaponType.GrenadeLauncher => _glMag,
            _                          => -1,
        };

        // HUD ammo readout: pistol shows "mag / reserve" (reserve ÷ magSize = mags).
        public string GetAmmoHudString()
        {
            switch (currentWeapon)
            {
                case WeaponType.Pistol:
                    int reserve = _inv != null ? _inv.CountItem(ItemKind.Ammo9mm) : 0;
                    string sil = SilencerAttached ? $"  [SIL {_silencerShots}]" : "";
                    return $"{_pistolMag} / {reserve}{sil}";
                case WeaponType.Shotgun:
                    int sres = _inv != null ? _inv.CountItem(ItemKind.ShotgunShells) : 0;
                    return $"{_shotgunMag} / {sres}";
                case WeaponType.GrenadeLauncher:
                    int gres = _inv != null ? _inv.CountItem(GrenadeItemFor(_currentGrenade)) : 0;
                    string loaded = _glMag > 0 ? $"{_glLoadedType}[{_glMag}]" : "empty";
                    return $"{loaded}  |  {_currentGrenade} x{gres}";
                default:
                    return "--";
            }
        }

        // ── Visuals / legacy HUD ────────────────────────────────────────────

        void UpdateVisuals()
        {
            if (axeVisual     != null) axeVisual.SetActive(currentWeapon == WeaponType.Axe);
            if (pistolVisual  != null) pistolVisual.SetActive(currentWeapon == WeaponType.Pistol);
            if (shotgunVisual != null) shotgunVisual.SetActive(currentWeapon == WeaponType.Shotgun);
        }

        void OnGUI()
        {
            if (!showLegacyHud) return; // PlayerHUD takes over when present

            GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            s.normal.textColor = new Color(0.8f, 0.8f, 0.6f);
            GUI.Label(new Rect(10, Screen.height - 52f, 340f, 20f),
                $"[1]Axe [2]Pistol [3]Shotgun — {GetWeaponDisplayName()}  Ammo: {GetAmmoHudString()}  (RMB heavy, R reload)", s);
        }
    }
}
