using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WindowsFormsApp1
{
    public enum ShopCategory
    {
        Armor,
        Weapons,
        Potions,
        Boosters
    }

    public sealed class ShopItemDef
    {
        public string Id { get; set; }
        public ShopCategory Category { get; set; }
        public int Tier { get; set; } // 1..5
        public string Name { get; set; }
        public string Subtitle { get; set; }
        public string Description { get; set; }
        public int Price { get; set; }
        public Color AccentColor { get; set; }
        public bool IsConsumable { get; set; }
        public int PowerValue { get; set; }
    }

    public static class ShopCatalog
    {
        public static int WeaponRank { get; set; }
        public static int ExtraCoinBonus { get; private set; }

        public static readonly List<ShopItemDef> Items = new List<ShopItemDef>
        {
            // БРОНЯ (T1..T5)
            new ShopItemDef
            {
                Id = "armor_1",
                Category = ShopCategory.Armor,
                Tier = 1,
                Name = "Кожанка",
                Subtitle = "-6% урона",
                Description = "Лёгкая кожаная броня. Снижает входящий урон на 6% в каждом забеге.",
                Price = 40,
                AccentColor = Color.Peru,
                PowerValue = 6
            },
            new ShopItemDef
            {
                Id = "armor_2",
                Category = ShopCategory.Armor,
                Tier = 2,
                Name = "Кольчуга",
                Subtitle = "-12% урона",
                Description = "Плетёная сталь. Снижает входящий урон на 12% и гасит часть ударов в шахтах.",
                Price = 95,
                AccentColor = Color.Silver,
                PowerValue = 12
            },
            new ShopItemDef
            {
                Id = "armor_3",
                Category = ShopCategory.Armor,
                Tier = 3,
                Name = "Латы стража",
                Subtitle = "-18% урона",
                Description = "Укреплённые пластины замка. Снижает входящий урон на 18%.",
                Price = 180,
                AccentColor = Color.SteelBlue,
                PowerValue = 18
            },
            new ShopItemDef
            {
                Id = "armor_4",
                Category = ShopCategory.Armor,
                Tier = 4,
                Name = "Обсидиан",
                Subtitle = "-24% урона",
                Description = "Вулканический панцирь. Снижает входящий урон на 24% и лучше держит серии атак.",
                Price = 320,
                AccentColor = Color.MediumPurple,
                PowerValue = 24
            },
            new ShopItemDef
            {
                Id = "armor_5",
                Category = ShopCategory.Armor,
                Tier = 5,
                Name = "Корона бездны",
                Subtitle = "-30% урона",
                Description = "Максимальная защита. Снижает входящий урон на 30% против элиты и боссов.",
                Price = 540,
                AccentColor = Color.Gold,
                PowerValue = 30
            },

            // ОРУЖИЕ (T1..T5)
            new ShopItemDef
            {
                Id = "wpn_1",
                Category = ShopCategory.Weapons,
                Tier = 1,
                Name = "Ржавый клинок",
                Subtitle = "+2 урон",
                Description = "Простой меч для старта. Добавляет +2 к урону ближнего боя и слеша.",
                Price = 45,
                AccentColor = Color.SaddleBrown,
                PowerValue = 2
            },
            new ShopItemDef
            {
                Id = "wpn_2",
                Category = ShopCategory.Weapons,
                Tier = 2,
                Name = "Меч наёмника",
                Subtitle = "+5 урон",
                Description = "Балансированный клинок. Добавляет +5 к урону ближнего боя.",
                Price = 105,
                AccentColor = Color.LightGray,
                PowerValue = 5
            },
            new ShopItemDef
            {
                Id = "wpn_3",
                Category = ShopCategory.Weapons,
                Tier = 3,
                Name = "Клинок рассвета",
                Subtitle = "+9 урон",
                Description = "Закалённое лезвие. Добавляет +9 к урону и быстрее сносит рядовых врагов.",
                Price = 195,
                AccentColor = Color.Turquoise,
                PowerValue = 9
            },
            new ShopItemDef
            {
                Id = "wpn_4",
                Category = ShopCategory.Weapons,
                Tier = 4,
                Name = "Жнец теней",
                Subtitle = "+14 урон",
                Description = "Тёмный клинок. Добавляет +14 к урону и усиливает контратаки.",
                Price = 350,
                AccentColor = Color.Crimson,
                PowerValue = 14
            },
            new ShopItemDef
            {
                Id = "wpn_5",
                Category = ShopCategory.Weapons,
                Tier = 5,
                Name = "Клеймор короля",
                Subtitle = "+20 урон",
                Description = "Тяжёлый двуручник. Добавляет +20 к урону ближнего боя и слеша.",
                Price = 580,
                AccentColor = Color.Gold,
                PowerValue = 20
            },

            // ЗЕЛЬЯ (T1..T5)
            new ShopItemDef
            {
                Id = "pot_1",
                Category = ShopCategory.Potions,
                Tier = 1,
                Name = "Слабое зелье",
                Subtitle = "+1 заряд [1]",
                Description = "Добавляет +1 заряд лечения [1]. В бою восстанавливает 35 HP за нажатие.",
                Price = 25,
                AccentColor = Color.IndianRed,
                IsConsumable = true,
                PowerValue = 1
            },
            new ShopItemDef
            {
                Id = "pot_2",
                Category = ShopCategory.Potions,
                Tier = 2,
                Name = "Зелье крови",
                Subtitle = "+2 заряда [1]",
                Description = "Добавляет +2 заряда лечения [1] для затяжных комнат и шахт.",
                Price = 55,
                AccentColor = Color.Crimson,
                IsConsumable = true,
                PowerValue = 2
            },
            new ShopItemDef
            {
                Id = "pot_3",
                Category = ShopCategory.Potions,
                Tier = 3,
                Name = "Эликсир жизни",
                Subtitle = "+3 заряда [1]",
                Description = "Добавляет +3 заряда лечения [1]. Помогает пережить ошибки на таймингах.",
                Price = 105,
                AccentColor = Color.HotPink,
                IsConsumable = true,
                PowerValue = 3
            },
            new ShopItemDef
            {
                Id = "pot_4",
                Category = ShopCategory.Potions,
                Tier = 4,
                Name = "Настой феникса",
                Subtitle = "+4 заряда [1]",
                Description = "Добавляет +4 заряда лечения [1] для высоких уровней и арены босса.",
                Price = 190,
                AccentColor = Color.OrangeRed,
                IsConsumable = true,
                PowerValue = 4
            },
            new ShopItemDef
            {
                Id = "pot_5",
                Category = ShopCategory.Potions,
                Tier = 5,
                Name = "Слёзы валькирии",
                Subtitle = "+6 зарядов [1]",
                Description = "Крупный запас лечения: +6 зарядов [1] для сложных забегов.",
                Price = 320,
                AccentColor = Color.Gold,
                IsConsumable = true,
                PowerValue = 6
            },

            // УСИЛИТЕЛИ (T1..T5)
            new ShopItemDef
            {
                Id = "bst_1",
                Category = ShopCategory.Boosters,
                Tier = 1,
                Name = "Щит искры",
                Subtitle = "+1 щит [2]",
                Description = "Добавляет +1 заряд щита [2], который поглощает один удар или снаряд.",
                Price = 35,
                AccentColor = Color.Cyan,
                IsConsumable = true,
                PowerValue = 1
            },
            new ShopItemDef
            {
                Id = "bst_2",
                Category = ShopCategory.Boosters,
                Tier = 2,
                Name = "Сфера огня",
                Subtitle = "+2 огня [F]",
                Description = "Добавляет +2 заряда огненного снаряда [F] для дистанционного урона.",
                Price = 70,
                AccentColor = Color.Orange,
                IsConsumable = true,
                PowerValue = 2
            },
            new ShopItemDef
            {
                Id = "bst_3",
                Category = ShopCategory.Boosters,
                Tier = 3,
                Name = "Стойкость духа",
                Subtitle = "+2 стойкости [3]",
                Description = "Добавляет +2 заряда укрепления [3] для снижения урона на время боя.",
                Price = 135,
                AccentColor = Color.LimeGreen,
                IsConsumable = true,
                PowerValue = 2
            },
            new ShopItemDef
            {
                Id = "bst_4",
                Category = ShopCategory.Boosters,
                Tier = 4,
                Name = "Печать жадности",
                Subtitle = "+1 монета/подбор",
                Description = "Увеличивает доход с монет и наград в следующих забегах (+1 к бонусу).",
                Price = 240,
                AccentColor = Color.Gold,
                IsConsumable = true,
                PowerValue = 1
            },
            new ShopItemDef
            {
                Id = "bst_5",
                Category = ShopCategory.Boosters,
                Tier = 5,
                Name = "Реликвия титана",
                Subtitle = "Щит + Огонь + Стойкость",
                Description = "Даёт +2 щита [2], +2 огня [F] и +2 стойкости [3]. Отличный набор перед боссом.",
                Price = 420,
                AccentColor = Color.Aqua,
                IsConsumable = true,
                PowerValue = 2
            }
        };

        public static List<ShopItemDef> GetByCategory(ShopCategory cat)
        {
            var res = new List<ShopItemDef>();
            for (int i = 0; i < Items.Count; i++)
                if (Items[i].Category == cat) res.Add(Items[i]);
            return res;
        }

        public static bool IsOwnedOrEquipped(ShopItemDef item)
        {
            if (item.Category == ShopCategory.Armor)
                return GameProgress.ArmorRank >= item.Tier;
            if (item.Category == ShopCategory.Weapons)
                return WeaponRank >= item.Tier;
            return false;
        }

        private static bool TrySpend(int price)
        {
            if (price <= 0) return true;
            if (GameProgress.Coins < price) return false;
            GameProgress.AddCoins(-price);
            return true;
        }

        public static bool TryBuy(ShopItemDef item, out string message)
        {
            if (item == null) { message = ""; return false; }

            if (!item.IsConsumable && IsOwnedOrEquipped(item))
            {
                message = "Уже открыто";
                return false;
            }

            if (item.Category == ShopCategory.Armor && item.Tier > GameProgress.ArmorRank + 1)
            {
                message = $"Сначала купи броню T{GameProgress.ArmorRank + 1}";
                return false;
            }

            if (item.Category == ShopCategory.Weapons && item.Tier > WeaponRank + 1)
            {
                message = $"Сначала купи оружие T{WeaponRank + 1}";
                return false;
            }

            if (!TrySpend(item.Price))
            {
                message = "Не хватает монет";
                return false;
            }

            switch (item.Category)
            {
                case ShopCategory.Armor:
                    GameProgress.ArmorRank = Math.Max(GameProgress.ArmorRank, item.Tier);
                    message = $"Экипировано: {item.Name}";
                    break;
                case ShopCategory.Weapons:
                    WeaponRank = Math.Max(WeaponRank, item.Tier);
                    message = $"Экипировано: {item.Name}";
                    break;
                case ShopCategory.Potions:
                    GameProgress.ExtraHearts += item.PowerValue;
                    message = $"Добавлено: {item.Subtitle}";
                    break;
                case ShopCategory.Boosters:
                    if (item.Id == "bst_1") GameProgress.ShieldCharges += item.PowerValue;
                    else if (item.Id == "bst_2") GameProgress.FireballCharges += item.PowerValue;
                    else if (item.Id == "bst_3") GameProgress.FortifyCharges += item.PowerValue;
                    else if (item.Id == "bst_4") ExtraCoinBonus += item.PowerValue;
                    else if (item.Id == "bst_5")
                    {
                        GameProgress.ShieldCharges += 2;
                        GameProgress.FireballCharges += 2;
                        GameProgress.FortifyCharges += 2;
                    }
                    message = $"Усиление получено: {item.Name}";
                    break;
                default:
                    message = "Готово";
                    break;
            }

            GameProgress.Save();
            return true;
        }

        public static void DrawItemIcon(Graphics g, ShopItemDef item, RectangleF r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = r.X + r.Width * 0.5f;
            float cy = r.Y + r.Height * 0.5f;

            using (var glow = new SolidBrush(Color.FromArgb(45, item.AccentColor)))
                g.FillEllipse(glow, r.X + 4f, r.Y + 4f, r.Width - 8f, r.Height - 8f);

            using (var brush = new SolidBrush(item.AccentColor))
            using (var pen = new Pen(Color.FromArgb(235, 240, 245), 2f))
            {
                switch (item.Category)
                {
                    case ShopCategory.Armor:
                        var shieldPts = new[]
                        {
                            new PointF(cx, r.Top + 8f),
                            new PointF(r.Right - 10f, r.Top + 16f),
                            new PointF(r.Right - 13f, r.Bottom - 16f),
                            new PointF(cx, r.Bottom - 6f),
                            new PointF(r.Left + 13f, r.Bottom - 16f),
                            new PointF(r.Left + 10f, r.Top + 16f)
                        };
                        g.FillPolygon(brush, shieldPts);
                        g.DrawPolygon(pen, shieldPts);
                        break;

                    case ShopCategory.Weapons:
                        using (var bladePen = new Pen(item.AccentColor, 6f) { StartCap = LineCap.Round, EndCap = LineCap.Triangle })
                            g.DrawLine(bladePen, r.Left + 14f, r.Bottom - 14f, r.Right - 12f, r.Top + 12f);
                        using (var guardPen = new Pen(Color.Gold, 4f))
                            g.DrawLine(guardPen, cx - 10f, cy - 2f, cx + 2f, cy + 10f);
                        break;

                    case ShopCategory.Potions:
                        g.FillRectangle(Brushes.SaddleBrown, cx - 5f, r.Top + 7f, 10f, 8f);
                        g.FillEllipse(brush, r.Left + 14f, r.Top + 16f, r.Width - 28f, r.Height - 24f);
                        g.DrawEllipse(pen, r.Left + 14f, r.Top + 16f, r.Width - 28f, r.Height - 24f);
                        break;

                    case ShopCategory.Boosters:
                        var starPts = new PointF[10];
                        for (int i = 0; i < 10; i++)
                        {
                            double ang = -Math.PI / 2 + i * Math.PI / 5;
                            float rad = (i % 2 == 0) ? r.Width * 0.36f : r.Width * 0.16f;
                            starPts[i] = new PointF(cx + (float)(Math.Cos(ang) * rad), cy + (float)(Math.Sin(ang) * rad));
                        }
                        g.FillPolygon(brush, starPts);
                        g.DrawPolygon(pen, starPts);
                        break;
                }
            }
        }
    }
}
