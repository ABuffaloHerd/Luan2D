using LuanSC.Data.Definitions;
using LuanSC.Data;
using LuanSC.Data.Components;
using LuanSC.Data.Components.Attacks;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Objects.Weapons
{
    public static class WeaponRegistry
    {
        [Register]
        public static Weapon Katana()
        {
            Pattern p = new();
            p.Mark(0, -1).Mark(0, -2);

            Weapon k = new Weapon("Katana", 10, p)
            {
                Glyph = (char)0x2F
            };

            // Dual strike
            k.Abilities.Add(new BasicAttack(k.Damage));
            k.Abilities.Add(new BasicAttack(k.Damage));

            return k;
        }

        [Register]
        public static Weapon Throngler()
        {
            Pattern p = new();
            p.Mark(0, -1).Mark(0, -2).Mark(0, -3).Mark(0, -4);
            p.Mark(1, 0).Mark(-1, 0).Mark(1, -1).Mark(-1, -1);
            Weapon t = new Weapon("The Throngler", 500, p)
            {
                Glyph = (char)0x2F
            }; // five hundred damage.

            t.Abilities.Add(new BasicAttack(t.Damage));

            t.Manufacturer = "From ancient times";
            t.Description = "A mysterious, absurdly powerful weapon of unknown origin.";

            return t;
        }

        [Register]
        public static Weapon Gun()
        {
            Pattern p = new();
            p.Mark(0, -1).Mark(0, -2).Mark(0, -3).Mark(0, -4);
            Weapon g = new Weapon("M1918", 8, p)
            {
                Glyph = (char)0x25
            };
            g.Abilities.Add(new RangedAttack(g.Damage) { Shots = 10 });
            g.Description = "Keep your friends close and your enemies dead. The M1918 Browning Automatic Rifle (BAR) is a family of American automatic rifles and light machine guns used by the United States and numerous other countries during the 20th century.";
            g.Manufacturer = "John Moses Browning";
            g.Costs.Add(new ResourceCost(ResourceType.AMMO, 10)); // one per bullet
            g.ClipSize = 20; // two bursts

            return g; // TODO: recoil?
        }

        // Hits everything in range
        [Register]
        public static Weapon Shotgun()
        {
            Pattern p = new();
            p.Mark(0, -1);
            p.Mark(1, -1);
            p.Mark(-1, -1);
            p.Mark(0, -2);
            p.Mark(1, -2);
            p.Mark(-1, -2);

            Weapon s = new Weapon("Shotgun", 6, p)
            {
                Glyph = (char)0xF0
            };
            s.Abilities.Add(new ShotgunAttack(s.Damage));
            s.Costs.Add(new ResourceCost(ResourceType.AMMO, 1)); // a shell per shot, Reload to refill
            s.ClipSize = 2;
            s.Description = "The Franchi SPAS-12 is a combat shotgun manufactured by Italian firearms company Franchi from 1979 to 2000.";
            s.Manufacturer = "Franchi";
            return s;
        }

        // No you cannot rocket jump
        [Register]
        public static Weapon RocketLauncher()
        {
            Pattern p = new();
            p.Mark(0, -1).Mark(0, -2).Mark(0, -3).Mark(0, -4).Mark(0, -5);

            Weapon r = new Weapon("Rocket Launcher", 30, p)
            {
                Glyph = (char)0xCD
            };
            r.Abilities.Add(new ExplosionAttack(r.Damage, radius: 2, core: 0, edgePercent: 25)); // 30, 19, 8
            r.Costs.Add(new ResourceCost(ResourceType.AMMO, 1)); // a rocket per shot, Reload to refill
            r.ClipSize = 3;
            r.Description = "The RPG-7 is a portable, reusable, unguided, shoulder-launched anti-tank rocket launcher.";
            r.Manufacturer = "Bazalt (Found in the aftermath of a war on terror)";
            return r;
        }

        [Register]
        public static Weapon Crossbow()
        {
            Pattern p = new();
            p.Mark(0, -4).Mark(0, -2).Mark(0, -3);
            Weapon c = new Weapon("Crossbow", 10, p)
            {
                Glyph = (char)0x1A
            };
            c.Abilities.Add(new RangedAttack(c.Damage));
            c.Costs.Add(new ResourceCost(ResourceType.AMMO, 1)); // a bolt per shot, Reload to refill
            c.ClipSize = 1;

            c.Description = "While Boom! Supplies.Inc specializes in explosives, their R&D Division is also known for cutting-edge weapon technologies. This crossbow is not a prime example.";
            c.Manufacturer = "Boom! Supplies.Inc";
            return c;
        }

        [Register]
        public static Weapon CompoundCrossbow()
        {
            Pattern p = new();
            p.Mark(0, -4).Mark(0, -2).Mark(0, -3).Mark(0, -4).Mark(0, -5).Mark(0, -6);
            Weapon c = new Weapon("Compound Crossbow", 30, p)
            {
                Glyph = (char)0x1A
            };
            c.Abilities.Add(new RangedAttack(c.Damage));
            c.Costs.Add(new ResourceCost(ResourceType.AMMO, 1)); // a bolt per shot, Reload to refill
            c.ClipSize = 1;
            c.Description = "The Boom! Supplies.Inc R&D Division have figured out a system of pulleys and springs that makes the crossbow more powerful, resulting in greater range and damage. A fine example of the R&D Division's engineering prowess.";
            c.Manufacturer = "Boom! Supplies.Inc";
            return c;
        }

        [Register]
        public static Weapon Stick()
        {
            Pattern p = new();
            p.Mark(0, -1);

            // TODO: p is never passed in. It's the same as the default range so nothing breaks, but it will if p changes.
            Weapon s = new Weapon("Stick", 4);
            s.Abilities.Add(new BasicAttack(s.Damage));
            return s;
        }

        // Duct tape unrifled musket tied to a trombone stand
        [Register]
        public static Weapon SentryGun()
        {
            Pattern p = new();
            p.Mark(0, -1).Mark(0, -2).Mark(0, -3).Mark(0, -4);

            Weapon g = new Weapon("Sentry Gun", 5, p);
            g.Abilities.Add(new RangedAttack(g.Damage));

            return g;
        }

        // TITAN APLU's arms
        [Register]
        public static Weapon HydraulicFists()
        {
            Pattern p = new();
            p.Mark(0, -1);

            Weapon f = new Weapon("Hydraulic Fists", 25, p);
            f.Abilities.Add(new BasicAttack(f.Damage));

            f.Description = "Repurposed industrial equipment works wonders against fleshy meat bags.";
            f.Manufacturer = "Luna";
            return f;
        }

        // Give em the hands
        [Register]
        public static Weapon Hands()
        {
            Pattern p = new();
            p.Mark(0, -1);
            // TODO: same as Stick, p is never passed in
            Weapon h = new Weapon("The Hands", 1);
            h.Abilities.Add(new BasicAttack(h.Damage));
            h.Description = "Give em the hands!";
            h.Manufacturer = "";
            return h;
        }

        public static Weapon ZaHando()
        {
            Weapon z = Hands();
            z.Name = "Za Hando";
            z.Damage = 100;
            z.Abilities.Clear();
            z.Abilities.Add(new BasicTrueDamageAttack(z.Damage));
            return z;
        }

        [Register]
        public static Weapon ManaLens()
        {
            Pattern p = new();
            p.Mark(0, -3);
            p.Mark(0, -4);
            p.Mark(0, -5);

            Weapon m = new Weapon("Mana Lens", 20, p)
            {
                Glyph = (char)0x15
            };
            m.Abilities.Add(new MagicAttack(m.Damage));

            m.Description = "Approved by the Institution of Magical Research's Weapon Division, this entry level lens helps focus magic energy and is perfect for beginners.";
            m.Manufacturer = "Institution of Magical Research";

            m.UsableBy = UnitClass.MAGE;
            return m;
        }

        [Register]
        public static Weapon AstralArray()
        {
            Pattern p = new();
            p.Mark(0, -3);
            p.Mark(0, -4);
            p.Mark(0, -5);
            p.Mark(0, -6);
            p.Mark(0, -7);

            Weapon a = new Weapon("Astral Array", 40, p)
            {
                Glyph = (char)0x15
            };
            a.Abilities.Add(new MagicAttack(a.Damage));
            a.Abilities.Add(new MagicAttack(a.Damage));

            a.Description = "Approved by the Institution of Magical Research's Weapon Division, this advanced lens array is more flexible than standard models and is suitable for experienced mages.";
            a.Manufacturer = "Institution of Magical Research";

            a.UsableBy = UnitClass.MAGE;

            return a;
        }

        [Register]
        public static Weapon WaterStaff()
        {
            Pattern p = new();
            p.Mark(0, -1).Mark(0, -2).Mark(0, -3);
            Weapon w = new Weapon("Water Staff", 15, p)
            {
                Glyph = (char)0xF4
            };

            MagicAttack water = new(w.Damage)
            {
                Element = Element.Water,
                EffectRadius = 2
            };

            w.Description = "Approved by the Institution of Magical Research's Weapon Division, this entry level staff is perfect for the budding elemental mage.";
            w.Manufacturer = "Institution of Magical Research";

            w.UsableBy = UnitClass.MAGE;

            w.Abilities.Add(water);
            return w;
        }

        [Register]
        public static Weapon GreatAxe()
        {
            Pattern p = new();
            p.Mark(0, -1);
            Weapon g = new Weapon("Great Axe", 50, p)
            {
                Glyph = (char)0xE7
            };
            g.Abilities.Add(new BasicAttack(g.Damage));
            g.Description = "You've been hit by, you've been struck by, truck";
            g.UsableBy = UnitClass.TANK;
            return g;
        }

        [Register]
        public static Weapon ChiXiao()
        {
            Pattern p = new();
            p.Mark(0, -1).Mark(0, -2);
            Weapon c = new Weapon("Chi Xiao", 60, p)
            { 
                Glyph = (char)0x2F
            };
            c.Abilities.Add(new BasicAttack(c.Damage));
            c.Abilities.Add(new BasicAttack(c.Damage));
            c.CritChanceModifier = 3f;
            c.Description = "";
            c.Manufacturer = "Unknown";
            c.UsableBy = UnitClass.GUARD;
            return c;
        }

        [Register]
        public static Weapon YingXiao()
        {
            Pattern p = new();
            p.Mark(0, -1).Mark(0, -2);
            Weapon y = new Weapon("Ying Xiao", 80, p)
            {
                Glyph = (char)0x2f
            };
            y.Abilities.Add(new BasicAttack(y.Damage));
            y.Description = "Rage made manifest.";
            y.Manufacturer = "Unknown";
            y.CritChanceModifier = 2.5f;
            y.UsableBy = UnitClass.GUARD;
            return y;
        }
    }
}
