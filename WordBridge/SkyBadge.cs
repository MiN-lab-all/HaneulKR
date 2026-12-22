using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Diagnostics;
using System.Reflection;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;
namespace WordBridge;

// The mod manager constructs a normal 80x80 UIImage even before mods are loaded.
// Add a non-interactive child on our own entry only, retaining the original image.
public sealed class SkyBadge : ModSystem
{
    public override bool IsLoadingEnabled(Mod mod) => !PreviousInstall.Active;
    sealed class Leaf : UIElement
    {
        public Asset<Texture2D> Atlas;
        protected override void DrawSelf(SpriteBatch sb){
            if(Atlas?.IsLoaded!=true)return;
            int f=(int)((Stopwatch.GetTimestamp()*12/Stopwatch.Frequency)%32);
            sb.Draw(Atlas.Value,GetDimensions().ToRectangle(),new Rectangle(f%8*80,f/8*80,80,80),Color.White);
        }
    }
    Leaf leaf;
    UIState last;
    long nextCheck;
    bool stopped;
    public override void Load(){if(!Main.dedServ)Main.OnPostDraw+=Refresh;}
    void Remove(){
        if(leaf!=null){leaf.Atlas=null;leaf.Remove();leaf=null;}
        last=null;
    }
    public override void Unload(){
        Main.OnPostDraw-=Refresh;
        Remove();
    }
    static UIImage Find(UIElement host,int depth){
        if(depth>12)return null;
        var t=host.GetType();
        if(t.FullName=="Terraria.ModLoader.UI.UIModItem"){
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
            if(t.GetProperty("ModName",flags)?.GetValue(host) as string!="WordBridge")return null;
            return t.GetField("_modIcon",flags)?.GetValue(host) as UIImage;
        }
        foreach(var c in host.Children){
            var found=Find(c,depth+1);
            if(found!=null)return found;
        }
        return null;
    }
    void Refresh(GameTime time){
        if(stopped||!Main.gameMenu)return;
        try{
            var menu=Main.MenuUI?.CurrentState;
            if(menu?.GetType().FullName!="Terraria.ModLoader.UI.UIMods"){
                if(last!=null)Remove();
                return;
            }
            long now=Stopwatch.GetTimestamp();
            if(menu==last&&now<nextCheck)return;
            var icon=Find(menu,0);
            nextCheck=now+Stopwatch.Frequency/(icon==null?4:2);
            if(icon==leaf?.Parent && last==menu)return;
            Remove();
            last=menu;
            if(icon==null)return;
            var tex=Mod.Assets.Request<Texture2D>("Sky",AssetRequestMode.ImmediateLoad);
            if(tex.Value.Width!=640||tex.Value.Height!=320){stopped=true;return;}
            leaf=new Leaf{Atlas=tex,IgnoresMouseInteraction=true};
            leaf.Width.Set(0,1);leaf.Height.Set(0,1);
            icon.Append(leaf);
            leaf.Recalculate();
        }catch(Exception){
            stopped=true;
            if(leaf!=null)leaf.Atlas=null;
            Mod.Logger.Warn("Using static WordBridge icon on this version of the mod manager.");
        }
    }
}