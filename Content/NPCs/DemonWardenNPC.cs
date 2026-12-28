using System.Collections.Generic;
using Gravebound.Common.Systems;
using Gravebound.Content.Items;
using Gravebound.Content.Items.Armor;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.UI;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.NPCs
{
    public class HellScripCurrency : CustomCurrencySingleCoin
    {
        public HellScripCurrency(int coinItemId, long currencyCap, string currencyTextKey)
            : base(coinItemId, currencyCap)
        {
            CurrencyTextKey = currencyTextKey;
            CurrencyTextColor = new Color(255, 145, 70);
        }
    }

    public class HellScripCurrencySystem : ModSystem
    {
        public static int CurrencyId { get; private set; } = -1;

        public static int EnsureRegistered()
        {
            if (CurrencyId == -1)
            {
                CurrencyId = CustomCurrencyManager.RegisterCurrency(
                    new HellScripCurrency(ModContent.ItemType<HellScrip>(), 9999L, "Mods.Gravebound.Items.HellScrip.DisplayName"));
            }
            return CurrencyId;
        }

        public override void PostSetupContent()
        {
            EnsureRegistered();
        }
    }

    [AutoloadHead]
    public class DemonWardenNPC : ModNPC
    {
        public const string ShopName = "HellScripContraband";

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 6;
            NPCID.Sets.ActsLikeTownNPC[Type] = true;
            NPCID.Sets.NoTownNPCHappiness[Type] = true;
            NPCID.Sets.SpawnsWithCustomName[Type] = true;
        }

        public override void SetDefaults()
        {
            NPC.townNPC = true;
            NPC.friendly = true;
            NPC.width = 28;
            NPC.height = 48;
            NPC.aiStyle = NPCAIStyleID.Passive;
            NPC.damage = 0;
            NPC.defense = 50;
            NPC.lifeMax = 5000;
            NPC.dontTakeDamage = true;
            NPC.knockBackResist = 0f;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
        }

        public override void AI()
        {
            // Always turn smoothly to face the closest player
            NPC.TargetClosest(faceTarget: true);
            if (NPC.HasValidTarget)
            {
                Player p = Main.player[NPC.target];
                if (System.Math.Abs(p.Center.X - NPC.Center.X) < 320f)
                {
                    NPC.direction = p.Center.X >= NPC.Center.X ? 1 : -1;
                }
            }
            NPC.spriteDirection = NPC.direction;
        }

        public override void FindFrame(int frameHeight)
        {
            NPC.spriteDirection = NPC.direction;
            NPC.frameCounter += System.Math.Abs(NPC.velocity.X) > 0.25f ? 1.6 : 1.0;
            if (NPC.frameCounter >= 9)
            {
                NPC.frameCounter = 0;
                NPC.frame.Y = (NPC.frame.Y + frameHeight) % (Main.npcFrameCount[Type] * frameHeight);
            }
        }

        public override List<string> SetNPCNameList()
        {
            return ["Malakor", "Vexis", "Cinder", "Azgoth"];
        }

        public override string GetChat()
        {
            return Main.rand.Next(3) switch
            {
                0 => "Mine the Brimstone pit, sinner. Hell-Scrip buys your freedom... or sharper iron.",
                1 => "That vault won't open for bare hands. A lockpick, enough Scrip, or the Pit Warden's head will do.",
                _ => "When you're ready to bleed for the surface, light The Black Chapel to the east."
            };
        }

        public override void SetChatButtons(ref string button, ref string button2)
        {
            button = "Contraband";
            button2 = "Summon Pit Warden";
        }

        public override void OnChatButtonClicked(bool firstButton, ref string shop)
        {
            if (firstButton)
            {
                shop = ShopName;
            }
            else
            {
                if (Main.netMode == NetmodeID.SinglePlayer)
                {
                    GraveboundSystem.Instance?.ServerSpawnWardenAdmin(NPC.Center);
                }
                else
                {
                    Main.NewText("Use /gb_spawnwarden or approach the east chamber to challenge the Warden of the Pit.", new Color(255, 165, 95));
                }
            }
        }

        public override void AddShops()
        {
            NPCShop shop = new(Type, ShopName);

            int currency = HellScripCurrencySystem.EnsureRegistered();

            shop.Add(new Item(ModContent.ItemType<AshenCleaver>())
            {
                shopCustomPrice = 8,
                shopSpecialCurrency = currency
            });

            shop.Add(new Item(ItemID.FieryGreatsword)
            {
                shopCustomPrice = 22,
                shopSpecialCurrency = currency
            });

            shop.Add(new Item(ItemID.HealingPotion)
            {
                shopCustomPrice = 2,
                shopSpecialCurrency = currency
            });

            shop.Add(new Item(ModContent.ItemType<VaultLockpick>())
            {
                shopCustomPrice = 6,
                shopSpecialCurrency = currency
            });

            shop.Add(new Item(ItemID.IronPickaxe)
            {
                shopCustomPrice = 4,
                shopSpecialCurrency = currency
            });

            shop.Add(new Item(ItemID.MoltenPickaxe)
            {
                shopCustomPrice = 18,
                shopSpecialCurrency = currency
            });

            shop.Add(new Item(ModContent.ItemType<BrimstoneInfusion>())
            {
                shopCustomPrice = 3,
                shopSpecialCurrency = currency
            });

            shop.Add(new Item(ModContent.ItemType<SoulTetherBell>())
            {
                shopCustomPrice = 8,
                shopSpecialCurrency = currency
            });

            shop.Add(new Item(ModContent.ItemType<LazarusIncense>())
            {
                shopCustomPrice = 20,
                shopSpecialCurrency = currency
            });

            shop.Add(new Item(ModContent.ItemType<PrisonRagsHood>())
            {
                shopCustomPrice = 2,
                shopSpecialCurrency = currency
            });

            shop.Add(new Item(ModContent.ItemType<PrisonRagsShirt>())
            {
                shopCustomPrice = 2,
                shopSpecialCurrency = currency
            });

            shop.Add(new Item(ModContent.ItemType<PrisonRagsPants>())
            {
                shopCustomPrice = 2,
                shopSpecialCurrency = currency
            });

            shop.Register();
        }

        public override bool CanTownNPCSpawn(int numTownNPCs) => false;
    }
}
