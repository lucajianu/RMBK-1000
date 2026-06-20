// Central enum for all item types in the game.
// Used by inventory, pickups, item receivers, and equipment checks.
namespace SurvivalHorrorDemo
{
    public enum ItemKind
    {
        None,
        Axe,
        Pistol,
        Ammo9mm,
        Shotgun,
        ShotgunShells,
        GasMask,
        RadioDetector,
        Fuse,
        KeycardLevel1,
        KeycardLevel2,
        KeycardLevel3,
        KeycardGeneric,
        Battery,
        Note,
        UpgradePart,
        NightVisionGoggles,
        HealthKit,
        StaminaPill,
        GlassBottle,
        Silencer,
        GrenadeLauncher,
        Grenade,            // "Standard Grenade"
        FreezeGrenade,
        FireGrenade,        // "Incendiary Grenade"
        Coolant,
        Fuel,
        GunpowderA,
        GunpowderB,
        AmmoBox9mm,
        SupplyToken,
        SovietMilitaryArmor,
        Jetpack
    }
}
