using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JadedCustomLevels
{
    public enum Kind { Tile, Object, Enemy }

    public enum Sit { Floor, Middle, Ceiling }

    // Everything that can be placed in a level. To add an enemy or object, add a line to All.
    public class Piece
    {
        public char Symbol;
        public string Name;
        public string Help;
        public Kind Kind;
        public Sit Sit;

        // Where to copy it from: a real level, and the script that identifies it there.
        public string Scene;
        public string Component;
        public string ObjectName; // only for pieces that share a script

        // Where the editor gets its picture. Without either, the copied object's own sprite is used.
        public string Prefab;
        public string Animator;

        public bool Paired;
        public Vector2Int Aim; // which way a turret fires

        public static readonly List<Piece> All = new List<Piece>
        {
            Tile('.', "Air", "Empty space."),
            Tile('#', "Ground", "Solid ground."),
            Tile('=', "Platform", "Jump up through it and stand on top."),
            Tile('^', "Spikes", "Hurt, and send you back."),
            Tile('~', "Pit", "Goes at the bottom of a hole."),
            Tile('w', "Water", "Dash into it to swim."),
            Tile('E', "Start", "Where the player starts."),
            Tile('X', "Exit", "Where the level ends."),

            Object('C', "Checkpoint", Sit.Floor, "Level1Section1Scene1", "CheckpointCW", "Respawn here after touching it.", prefab: "ShrineSprite"),
            Object('d', "Dash target", Sit.Middle, "Level1Section4Scene1", "DashableCW", "Dash to it in mid-air.", prefab: "DashableSprite"),
            Object('r', "Dash crystal", Sit.Middle, "Level3Section3Scene3", "ResetCrystalCW", "Gives your air dash back.", animator: "ResetCrystal"),
            Object('i', "Icicle", Sit.Ceiling, "Level1Section4Scene1", "IcicleControllerCW", "Hangs from a ceiling. Dash into it to drop it.", animator: "Icicle"),
            Object('b', "Crumble block", Sit.Middle, "Level2Section5Scene1", "CrumbleBlockCW", "Breaks when stood on. One is about 7 tiles wide.", animator: "Crumble"),
            Object('v', "Vent", Sit.Middle, "Level2Section5Scene1", "VentCW", "Paint a tall area. Lifts you while gliding."),
            Object('u', "Glider", Sit.Middle, "Level2Section5Scene1", "GliderControllerCW", "Grab it to glide."),
            Object('n', "Cannon", Sit.Middle, "Level3Section3Scene3", "CannonCW", "Fires you where you aim.", prefab: "CoralCannonSprite"),
            Object('o', "Warp bubble", Sit.Middle, "Level3Section3Scene3", "BubbleCW", "Place two, in water. Swim into one, come out of the other.", animator: "Bubble", paired: true),
            Object('z', "Zipline end", Sit.Middle, "Level2Section2Scene1", "ZiplineCW", "Place two. Dash to one to ride.", paired: true),
            Hazard('s', "Sawblade", "Runs along the floor between walls and ledges. Stays still in mid-air.", null),
            Hazard('t', "Tire", "Bounces you straight up.", "TrothTire"),
            Turret('4', "Turret, left", Vector2Int.left),
            Turret('6', "Turret, right", Vector2Int.right),
            Turret('8', "Turret, up", Vector2Int.up),
            Turret('2', "Turret, down", Vector2Int.down),

            Enemy('B', "Brrmite", Sit.Floor, "Level1Section1Scene1", "BrrmiteCW", "BrrmiteSprite"),
            Enemy('P', "Peakling", Sit.Floor, "Level1Section1Scene1", "PeaklingCW", "PeaklingSprite"),
            Enemy('S', "Phyxnic Soldier", Sit.Floor, "Level1Section4Scene1", "PhyxnicSoldierCW", "PhyxnicSoldierSprite", "Phyxnic Soldier"),
            Enemy('U', "Phyxnic Scout", Sit.Floor, "Level1Section4Scene1", "PhyxnicSoldierCW", "PhyxnicSoldierClubSprite", "Phyxnic Scout"),
            Enemy('G', "Frost Guard", Sit.Floor, "Level1Section4Scene1", "FrostGuardCW", "FrostGuardSprite"),
            Enemy('D', "Stosian Drone", Sit.Middle, "Level1Section4Scene1", "StosianDroneCW", "DroneSprite"),
            Enemy('M', "Stosian Bombardier", Sit.Middle, "Level1Section4Scene1", "StosianBombardierCW", "BombardierSprite"),
            Enemy('L', "Mole", Sit.Floor, "Level1Section3Scene2", "MoleCW", "MoleSprite"),
            Enemy('H', "Stinger Hive", Sit.Middle, "Level2Section5Scene1", "HiveCW", "HiveSprite"),
            Enemy('N', "Stinger", Sit.Middle, "Level2Section5Scene1", "StingerCW", "StingerSprite"),
            Enemy('R', "Proto", Sit.Floor, "Level2Section5Scene1", "ProtoCW", "ProtoSprite"),
            Enemy('W', "Phyxnic Watcher", Sit.Middle, "Level2Section5Scene1", "PhyxnicWatcherCW", "PhyxnicWatcherSprite"),
            Enemy('T', "Thorn Mech", Sit.Floor, "Level2Section2Scene1", "ThornMechCW", "ThornMechSprite"),
            Enemy('Y', "Phyxnic Sentry", Sit.Floor, "Level3Section3Scene3", "PhyxnicSentryCW", "PhyxnicSentrySprite"),
            Enemy('K', "Stosian Striker", Sit.Floor, "Level3Section3Scene3", "StosianStrikerCW", "StosianStrikerSprite"),
            Enemy('F', "Boulderfish", Sit.Middle, "Level3Section3Scene3", "BoulderfishCW", "BoulderfishSprite"),
            Enemy('J', "Slammerhead", Sit.Floor, "Level3Section3Scene3", "SlammerheadCW", "SlammerheadSprite"),
            Enemy('A', "Sealine", Sit.Middle, "Level3Section2Scene1", "SealineCW", "SealineSprite"),
        };

        public static readonly string Symbols = new string(All.Select(p => p.Symbol).ToArray());

        public static readonly HashSet<char> Enemies = new HashSet<char>(All.Where(p => p.Kind == Kind.Enemy).Select(p => p.Symbol));

        public static Piece Of(char symbol) => All.Find(p => p.Symbol == symbol);

        // Areas are painted by dragging. Anything else is placed one click at a time.
        public bool IsArea => Symbol == 'v' || (Kind == Kind.Tile && Symbol != 'E' && Symbol != 'X');

        private static Piece Tile(char symbol, string name, string help)
        {
            return new Piece { Symbol = symbol, Name = name, Help = help, Kind = Kind.Tile };
        }

        private static Piece Object(char symbol, string name, Sit sit, string scene, string component, string help,
            string prefab = null, string animator = null, bool paired = false)
        {
            return new Piece
            {
                Symbol = symbol, Name = name, Help = help, Kind = Kind.Object, Sit = sit,
                Scene = scene, Component = component,
                Prefab = prefab, Animator = animator, Paired = paired,
            };
        }

        private static Piece Hazard(char symbol, string name, string help, string animator)
        {
            return new Piece { Symbol = symbol, Name = name, Help = help, Kind = Kind.Object, Sit = Sit.Middle, Prefab = "TrothSaw", Animator = animator };
        }

        private static Piece Turret(char symbol, string name, Vector2Int aim)
        {
            Piece turret = Object(symbol, name, Sit.Middle, "Level2Section6Boss", "TrothTurretCW", "Fires every second. Put it against a wall.");
            turret.Aim = aim;
            return turret;
        }

        private static Piece Enemy(char symbol, string name, Sit sit, string scene, string component, string prefab, string objectName = null)
        {
            return new Piece
            {
                Symbol = symbol, Name = name, Kind = Kind.Enemy, Sit = sit,
                Help = sit == Sit.Floor ? "Stands on the ground." : "Flies or floats.",
                Scene = scene, Component = component, ObjectName = objectName, Prefab = prefab,
            };
        }
    }
}
