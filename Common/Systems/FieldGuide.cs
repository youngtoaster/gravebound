using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace Gravebound.Common.Systems
{
    // A client draws the guide. Only the server can open the testing tabs in multiplayer.
    [Autoload(Side = ModSide.Client)]
    public sealed class FieldGuide : ModSystem
    {
        private static bool _admin, _returnInventory, _pressed, _wasDown;
        private static int _tab, _selected, _pin = -1, _cast = 1;
        private static Option? _confirm;
        private static Texture2D _map;
        internal static bool Visible { get; private set; }
        private static Vector2 _origin, _mouse;
        private static float _zoom;
        private static readonly Color Gold = new(246, 191, 110), Ink = new(15, 17, 28), Red = new(246, 121, 99);
        private static readonly Color Mint = new(111, 227, 192), Text = new(241, 239, 232), Soft = new(174, 188, 211);
        private static SpriteBatch Batch => Main.spriteBatch;
        private static Vector2 View => new(Main.screenWidth / Main.UIScale, Main.screenHeight / Main.UIScale);
        private readonly record struct Option(TestAction Action, string Name, string Detail, bool Confirm = false);

        private static readonly Option[] Travel = {
            new(TestAction.Temple, "Revival Temple", "Land beside the altar"),
            new(TestAction.Prison, "Hell Prison", "Visit the intake cells"),
            new(TestAction.Return, "Go back", "Previous location"),
            new(TestAction.Market, "Market", "Demon Warden shop"),
            new(TestAction.Quarry, "Quarry", "Brimstone veins"),
            new(TestAction.Vault, "Vault", "Gear recovery"),
            new(TestAction.Arena, "Warden's Pit", "Boss arena"),
            new(TestAction.Chapel, "Black Chapel", "Escape altar"),
            new(TestAction.Spawn, "World spawn", "Return to the surface")
        };
        private static readonly Option[] Encounters = {
            new(TestAction.Merchant, "Demon Warden", "Summon a merchant"),
            new(TestAction.Guard, "Iron Imp Guard", "Summon a guard"),
            new(TestAction.Wraith, "Ritual Wraith", "Summon a spirit"),
            new(TestAction.Warden, "Warden of the Pit", "Summon the boss"),
            new(TestAction.Alert, "Toggle alarm", "Change guard hostility"),
            new(TestAction.Restock, "Regrow ore", "Restore empty veins"),
            new(TestAction.StopRitual, "Cancel ritual", "End the active chant", true),
            new(TestAction.Coins, "Test currency", "10 gold + 50 Hell-Scrip"),
            new(TestAction.Status, "Server status", "Show counts in chat")
        };
        private static readonly Option[] Tests = {
            new(TestAction.Ghost, "Ghost mode", "Toggle your spirit form"),
            new(TestAction.Revive, "Revive spirits", "Revive all free spirits", true),
            new(TestAction.Recover, "Restore my gear", "Return your stored items"),
            new(TestAction.Enter, "Serve sentence", "Store your gear and enter prison", true),
            new(TestAction.Wipe, "Group capture", "Imprison all active players", true),
            new(TestAction.Free, "Free everyone", "Release prisoners and return gear", true),
            new(TestAction.BuildPrison, "Rebuild prison", "Replace all tiles inside the Gaol", true),
            new(TestAction.BuildTemple, "New temple", "Build over a new surface site", true),
            new(TestAction.AllItems, "All items", "Give one of every mod item")
        };

        internal static void Open(bool admin)
        {
            if (Main.dedServ || Main.gameMenu || PortalCutsceneSystem.Instance?.IsPlaying == true) return;
            if (!Visible) _returnInventory = Main.playerInventory;
            Main.playerInventory = false;
            Visible = true;
            _admin = admin;
            _tab = 0;
            _confirm = null;
            _wasDown = Main.mouseLeft;
            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        internal static void OpenMap()
        {
            Open(false);
            if (Visible) _tab = 5;
        }

        private static void Close(bool restore = true)
        {
            if (!Visible) return;
            Visible = _admin = false;
            _confirm = null;
            if (restore) Main.playerInventory = _returnInventory;
            SoundEngine.PlaySound(SoundID.MenuClose);
        }

        public override void ClearWorld()
        {
            Visible = _admin = _wasDown = _returnInventory = false;
            _selected = _tab = 0;
            _pin = -1;
            _confirm = null;
        }
        public override void Unload()
        {
            ClearWorld();
            Texture2D old = _map;
            _map = null;
            if (old != null) Main.QueueMainThreadAction(() => old.Dispose());
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (!Visible) return;
            if (Main.gameMenu || Main.LocalPlayer.dead || PortalCutsceneSystem.Instance?.IsPlaying == true)
            { Close(false); return; }
            Main.LocalPlayer.mouseInterface = true;
            if (Main.playerInventory || (Main.keyState.IsKeyDown(Keys.Escape) && Main.oldKeyState.IsKeyUp(Keys.Escape)))
            {
                Main.playerInventory = false;
                if (_confirm != null) _confirm = null;
                else Close();
            }
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int pos = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
            layers.Insert(pos < 0 ? layers.Count : pos,
                new LegacyGameInterfaceLayer("Gravebound: Field guide", Draw, InterfaceScaleType.UI));
        }

        private static Vector2 At(float x, float y) => _origin + new Vector2(x, y) * _zoom;
        private static void Box(int x, int y, int w, int h, Color color)
        {
            Vector2 a = At(x,y), b = At(x+w,y+h);
            Batch.Draw(TextureAssets.MagicPixel.Value, new Rectangle((int)a.X, (int)a.Y,
                (int)b.X - (int)a.X, (int)b.Y - (int)a.Y), color);
        }

        private static void Label(string text, int x, int y, int width, Color color, float scale = .88f)
        {
            if (string.IsNullOrEmpty(text)) return;
            var font = FontAssets.MouseText.Value;
            float size = Math.Min(scale, width / Math.Max(1f, font.MeasureString(text).X));
            Utils.DrawBorderString(Batch, text, At(x, y), color, size * _zoom);
        }

        private static bool Button(int x, int y, int w, int h, string name, bool selected = false,
            string detail = null, bool warn = false)
        {
            bool hot = new Rectangle(x,y,w,h).Contains(_mouse.ToPoint());
            Color accent = warn ? Red : selected ? Gold : Mint;
            Box(x,y,w,h,hot ? new Color(58,68,84) : selected ? new Color(67,50,40) : new Color(32,39,56));
            if (hot || selected || warn) Box(x,y,3,h,accent);
            Label(name,x+12,y+(detail == null ? (h-20)/2 : 10),w-23,selected || hot || warn ? accent : Text);
            if (detail != null) Label(detail,x+12,y+36,w-23,Soft,.76f);
            if (!hot || !_pressed) return false;
            _pressed = Main.mouseLeftRelease = false;
            SoundEngine.PlaySound(SoundID.MenuTick);
            return true;
        }

        private static void Icon(int type, int x, int y, int size)
        {
            Main.instance.LoadItem(type);
            Texture2D texture = TextureAssets.Item[type].Value;
            Rectangle frame = Main.itemAnimations[type]?.GetFrame(texture) ?? texture.Bounds;
            float scale = size * _zoom / Math.Max(frame.Width,frame.Height);
            Batch.Draw(texture,At(x,y),frame,Color.White,0,new Vector2(frame.Width,frame.Height)*.5f,
                scale,SpriteEffects.None,0);
        }

        private static bool Draw()
        {
            Player p = Main.LocalPlayer;
            if (Main.gameMenu || p == null || !p.active || RecipeBook.Entries.Count == 0 ||
                PortalCutsceneSystem.Instance?.IsPlaying == true) return true;
            _pressed = Main.mouseLeft && !_wasDown;
            _wasDown = Main.mouseLeft;
            _zoom = Math.Min(1f, Math.Min((View.X - 12) / 740, (View.Y - 12) / 470));
            _origin = (View - new Vector2(740,470)*_zoom)*.5f;
            if (!Visible)
            {
                if (Main.playerInventory && p.chest == -1 && p.talkNPC == -1)
                {
                    _origin = new Vector2(View.X/2 - 96*_zoom,View.Y - 58*_zoom);
                    _mouse = (Main.MouseScreen - _origin) / _zoom;
                    if (new Rectangle(0,0,192,35).Contains(_mouse.ToPoint())) p.mouseInterface = true;
                    if (Button(0,0,192,35,"Gravebound recipes",true)) Open(false);
                }
                else if (!Main.playerInventory && !Main.mapFullscreen && !Main.drawingPlayerChat)
                    DrawObjective(p);
                return true;
            }
            p.mouseInterface = true;
            _mouse = (Main.MouseScreen - _origin) / _zoom;
            Box(-2,-2,744,474,new Color(123,94,63));
            Box(0,0,740,470,Ink);
            Box(0,0,740,3,Gold);
            Label("GRAVEBOUND",20,15,170,Gold,1.12f);
            Label(_admin ? "ADMIN   /   TESTING" : "FIELD GUIDE",191,20,227,Soft,.78f);
            if (_confirm == null && Button(476,11,154,30,_tab == 5 ? "Back to items" : "Prison map",_tab == 5))
                _tab = _tab == 5 ? 0 : 5;
            if (Button(639,11,84,30,"Close")) { Close(); return true; }
            if (_confirm is Option confirm)
            {
                Label("CONFIRM ACTION",52,111,595,Red,1.1f);
                Label(confirm.Name,52,159,618,Text,1.32f);
                Label(confirm.Detail,52,210,622,Gold,1f);
                Label("This changes the live world or player state. Use a backup for testing.",52,252,630,Soft);
                if (Button(52,326,218,47,"Cancel")) _confirm = null;
                if (Button(288,326,218,47,"Confirm",warn:true)) { Close(false); AdminTools.Request(confirm.Action); }
                return true;
            }
            string[] tabs = { "Items & recipes","Travel","Encounters","Testing","Previews" };
            if (_admin)
            {
                for (int i=0; i<tabs.Length; i++)
                    if (Button(17+i*142,54,136,34,tabs[i],_tab==i)) _tab = i;
            }
            else
            {
                Label(_tab == 5 ? "THE ASHEN GAOL   /   HOLLOW CROWN" :
                    "All recipes are crafted by hand. Pin one to track your materials.",20,60,692,Soft);
            }
            if (_tab == 0) DrawRecipes(p);
            else if (_tab == 5) DrawMap(p);
            else if (_tab == 4) DrawScenes();
            else
            {
                var actions = _tab == 1 ? Travel : _tab == 2 ? Encounters : Tests;
                for (int i=0; i<actions.Length; i++)
                {
                    Option opt = actions[i];
                    if (!Button(17+i%3*238,112+i/3*90,229,77,opt.Name,detail:opt.Detail,warn:opt.Confirm)) continue;
                    if (opt.Confirm) _confirm = opt;
                    else
                    {
                        if (_tab == 1 || opt.Action == TestAction.Ghost) Close(false);
                        AdminTools.Request(opt.Action);
                    }
                    return true;
                }
                Label(_tab == 1 ? "Visiting keeps your equipment. Use Testing to enter as a prisoner."
                    : "Testing affects this world. Red actions ask for confirmation.",22,414,688,Gold);
            }
            return true;
        }

        private static void DrawRecipes(Player p)
        {
            var book = RecipeBook.Entries;
            int page = _selected / 7, pages = (book.Count + 6)/7;
            int start = page * 7;
            for (int i=start; i<Math.Min(start+7,book.Count); i++)
            {
                Blueprint row = book[i];
                int y = 104 + (i-start)*43;
                if (Button(17,y,283,39,"",i==_selected)) _selected=i;
                Icon(row.Type,40,y+19,27);
                Label(row.Name,62,y+8,190,Text,.8f);
                if (row.Ready(p)) Label("OK",263,y+9,30,Mint,.76f);
            }
            if (Button(17,413,87,36,"Prev")) _selected=((page+pages-1)%pages)*7;
            Label($"{page+1} / {pages}",135,421,65,Soft);
            if (Button(213,413,87,36,"Next")) _selected=((page+1)%pages)*7;
            Blueprint b = book[_selected];
            Icon(b.Type,351,134,52);
            Label(b.Name + (b.Amount>1 ? $"  x{b.Amount}" : ""),390,108,322,Gold,1.05f);
            int ways = book.Count(row=>row.Type==b.Type);
            string variant = ways == 1 ? "" : $"   /   Option {_selected-book.FindIndex(row=>row.Type==b.Type)+1} of {ways}";
            Label("By hand"+variant,390,137,320,Soft,.78f);
            for (int i=0; i<b.Parts.Length; i++)
            {
                var part = b.Parts[i];
                int y=174+i*41, have=part.Owned(p);
                Box(319,y,403,37,new Color(23,29,44));
                Icon(part.Type,340,y+18,24);
                Label(part.Name,364,y+7,228,Text,.85f);
                Label($"{have} / {part.Amount}",606,y+7,109,have>=part.Amount?Mint:Gold);
            }
            bool ready=b.Ready(p);
            Label(ready?"Ready in Terraria's crafting list":"Gather the missing materials",322,306,394,ready?Mint:Soft);
            if (Button(319,339,193,38,_pin==_selected?"Unpin recipe":"Pin to HUD",_pin==_selected))
                _pin = _pin==_selected ? -1 : _selected;
            if (Button(521,339,201,38,"Open crafting")) { Close(false); Main.playerInventory=true; Recipe.FindRecipes(); return; }
            if (_admin)
            {
                if (Button(319,393,114,49,"Materials")) AdminTools.Request(TestAction.Materials,_selected);
                for (int i=0; i<3; i++)
                {
                    int n=i==0?1:i==1?10:99;
                    if (Button(440+i*96,393,90,49,$"Give {n}")) AdminTools.Request(TestAction.Give,_selected,n);
                }
            }
            else Label("Counts include the items you carry in your inventory.",320,404,399,Soft,.8f);
        }

        // Use the generator's exact tile grid instead of drawing a separate, drifting diagram.
        private static void DrawMap(Player player)
        {
            var sys = GraveboundSystem.Instance;
            if (sys.PrisonGenerated && !sys.Crown)
            {
                Label("LEGACY GAOL   /   LAYOUT " + sys.PrisonLayoutVersion,33,130,644,Gold,1.1f);
                Label("Cells and quarry lie west. The merchant is in the lower market.",33,186,648,Text);
                Label("Head east for the vault above and the chapel below.",33,227,648,Text);
                Label("The host can switch to the Hollow Crown in Testing. Back up the world first.",33,313,660,Soft);
                return;
            }
            const int w = GaolPlan.Width, h = GaolPlan.Height;
            if (_map == null)
            {
                var plan = GaolPlan.Build();
                Color[] pixels = new Color[w*h];
                for (int y=0; y<h; y++)
                for (int x=0; x<w; x++)
                    pixels[y*w+x] = plan.Tiles[x,y] switch {
                        GaolPlan.Block.Iron => new Color(103,110,140),
                        GaolPlan.Block.Brass => Gold, GaolPlan.Block.Ore => Red,
                        GaolPlan.Block.Platform => Mint, GaolPlan.Block.Chain => new Color(117,87,75),
                        GaolPlan.Block.Air => plan.Walls[x,y] switch {
                            GaolPlan.Back.Ember => new Color(87,38,38),
                            GaolPlan.Back.Red => new Color(74,42,31),
                            GaolPlan.Back.Cage => new Color(32,46,59),
                            _ => new Color(36,34,49)
                        },
                        _ => new Color(8,9,17)
                    };
                _map = new Texture2D(Main.instance.GraphicsDevice,w,h);
                _map.SetData(pixels);
            }
            int px = (int)player.Center.X/16 - sys.PrisonTileBounds.X;
            int py = (int)player.Center.Y/16 - sys.PrisonTileBounds.Y;
            bool here = sys.PrisonGenerated && px>=0 && px<w && py>=0 && py<h;
            Label(here ? "YOU   /   "+GaolPlan.District(px,py) : "PRISON PLAN   /   220 x 72",40,106,420,Gold);
            Label(sys.PrisonEscapeAlerted ? "GUARDS ALERT" : "GUARDS CALM",546,106,158,sys.PrisonEscapeAlerted?Red:Mint);
            Batch.Draw(_map,At(40,147),null,Color.White,0,Vector2.Zero,3*_zoom,SpriteEffects.None,0);
            void Site(int x,int y,string name,int width)
            {
                int cx=40+x*3,cy=147+y*3;
                Box(cx-width/2-2,cy-30,width+4,18,Ink*.92f);
                Label(name,cx-width/2,cy-30,width,Text,.65f);
                Box(cx-2,cy-8,5,5,Gold);
            }
            Site(GaolPlan.Spawn,21,"INTAKE",52);
            Site(79,21,"WATCH",54);
            Site(134,21,"SENTENCES",79);
            Site(GaolPlan.Vault,21,"VAULT",50);
            Site(23,42,"FORGE",48);
            Site(GaolPlan.Market,42,"MARKET",61);
            Site(134,42,"BRIDGE",57);
            Site(193,42,"CHOIR",47);
            Site(24,63,"QUARRY",62);
            Site(77,63,"SMUGGLERS",84);
            Site(GaolPlan.Pit,63,"WARDEN",64);
            Site(GaolPlan.Chapel,63,"CHAPEL",60);
            if (here)
            {
                Box(40+px*3-5,147+py*3-5,11,11,Ink);
                Box(40+px*3-3,147+py*3-3,7,7,Mint);
            }
            Label("Green platforms connect the decks. Jump to climb or hold Down to descend.",40,383,651,Mint,.82f);
            Label("Mine in the west. Recover gear upstairs. Escape at the lower east altar.",40,416,651,Soft,.8f);
        }

        private static void DrawScenes()
        {
            Label("Preview locally without changing your gear, location or health.",22,118,689,Soft);
            Label("Cast size",22,176,114,Gold);
            for (int i=1; i<=8; i++)
                if (Button(128+(i-1)*74,166,62,41,i.ToString(),_cast==i)) _cast=i;
            string[] names={"Portal grab","Pentagram seal","Resurrection"};
            for (int i=0; i<3; i++)
                if (Button(17+i*238,258,229,68,names[i],detail:"Play preview"))
                {
                    var actors = new List<(byte,string)>();
                    for (int a=0; a<_cast; a++) actors.Add(((byte)Main.myPlayer,Main.LocalPlayer.name));
                    Close(false);
                    PortalCutsceneSystem.Instance?.StartCutscene(actors,(CutsceneMode)i,true);
                }
            Label("Stop a scene with /gb_scene stop. Practice uses your real inventory.",22,346,677,Gold);
            if (Button(17,390,229,46,"Practice rescue")) { Close(false); GraveboundSystem.Instance.Practice(1); }
            if (Button(255,390,229,46,"Practice banishment")) { Close(false); GraveboundSystem.Instance.Practice(2); }
            if (Button(493,390,229,46,"End practice")) { Close(false); GraveboundSystem.Instance.Practice(0); }
        }

        private static void DrawObjective(Player p)
        {
            var goal = GraveboundSystem.Instance.Objective(p);
            _origin = new Vector2(17,Math.Min(193,View.Y*.37f));
            if (goal.Title != null)
            {
                Box(0,0,420,89,Ink*.94f);
                Box(0,0,3,89,Gold);
                Label(goal.Title,14,9,393,Gold,.81f);
                Label(goal.Step,14,34,393,Text,.86f);
                Label(goal.Detail,14,60,393,Soft,.78f);
                _origin.Y+=95*_zoom;
            }
            if (_pin < 0 || _pin >= RecipeBook.Entries.Count) return;
            Blueprint b=RecipeBook.Entries[_pin];
            bool ready=b.Ready(p);
            Box(0,0,420,64,Ink*.94f);
            Box(0,0,3,64,Mint);
            Icon(b.Type,28,31,35);
            Label((ready?"READY   /   ":"PINNED   /   ")+b.Name,56,9,350,Mint,.82f);
            Label(b.Progress(p),56,34,352,Text,.79f);
        }
    }
}
