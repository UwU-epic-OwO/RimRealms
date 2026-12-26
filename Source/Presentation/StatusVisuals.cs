using RimWorld;
using UnityEngine;
using Verse;
using C = RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    bool ProjectsAura => build?.Rank(C.Paladin) >= 6 && Caster.IsFreeColonist && Ready;
    bool ProjectsGuidance => guidedUntil > PowerTick && WarCleric && Ready;

    bool VisibleStatus => Caster.Spawned && !Caster.Dead && Caster.Map == Find.CurrentMap &&
        !Caster.Position.Fogged(Caster.Map) && !Caster.IsPsychologicallyInvisible();

    // Cosmetic motes only. The silhouettes below also remain visible when paused.
    void StatusParticles()
    {
        bool stun=Caster.stances?.stunner?.Stunned==true;
        bool ward=Armored;
        bool speed=Hasted||Surging;
        if(!ward && !Shielded && !speed && !Raging && !ProjectsAura && !ProjectsGuidance &&
           !stun && inspiredUntil<=PowerTick)return;
        if(!VisibleStatus || !Find.CameraDriver.CurrentViewRect.Contains(Caster.Position))return;
        float angle=(PowerTick*3+Caster.thingIDNumber)%360;
        var offset=Vector3Utility.FromAngleFlat(angle)*.62f;
        var data=FleckMaker.GetDataStatic(Caster.DrawPos+offset,Caster.Map,FleckDefOf.MicroSparksFast,.64f);
        data.instanceColor=stun ? new Color(1f,.35f,.65f) : Shielded ? new Color(.24f,.87f,1f) :
            ward ? new Color(.69f,.42f,1f) : Raging ? new Color(1f,.27f,.04f) :
            speed ? new Color(.24f,1f,.61f) : new Color(1f,.78f,.17f);
        data.velocitySpeed=.6f;
        data.velocityAngle=stun?180f:0f;
        Caster.Map.flecks.CreateFleck(data);
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        if (ProjectsAura && VisibleStatus)
            DrawReach(build.Rank(C.Paladin) >= 18 ? 12f : 6f);
        if ((spiritsLeft|bladesLeft|weaponLeft)!=0 && VisibleStatus){
            if(spiritsLeft>0)DrawReach(4);
            if(bladesLeft>0)DrawReach(3,BladesPlaced);
            if(weaponLeft>0)DrawReach(8);
        }
        if (ProjectsGuidance && VisibleStatus)
            DrawReach(9f);
    }

    void DrawReach(float radius,bool placed=false)
    {
        Vector3 center = (placed?bladeAnchor:Caster.Position).ToVector3Shifted();
        center.y = AltitudeLayer.MoteLow.AltitudeFor();
        int count = Mathf.RoundToInt(radius * 6f);
        for (int i=0; i<count; i++)
            Stamp(center + Vector3Utility.FromAngleFlat(360f*i/count)*radius, StatusInk.Gold, .18f, .23f);
    }

    public override void PostDraw()
    {
        if(CastingSpell && VisibleStatus && (spells.cast=="meteorSwarm" || AreaRule.For(spells.cast)!=null)){
            var cell=spells.target is {Spawned:true} aim && aim.Map==Caster.Map?aim.Position:spells.destination;
            int left=spells.release-PowerTick;
            if(left>=0 && cell.InBounds(Caster.Map) && !cell.Fogged(Caster.Map)){
                if(spells.cast=="meteorSwarm"){if(left<60)SpellBursts.Fall(cell.ToVector3Shifted(),left);}
                else SpellBursts.Gather(AreaRule.For(spells.cast),cell,left);
            }
        }
        DrawBlastWarmup();
        DrawTrapMarks();
        if((chillEnd|slowEnd|blindEnd|enfeebleEnd|baneEnd|curseEnd)!=0 && VisibleStatus && !Veiled){
            var mark=Caster.DrawPos;
            mark.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
            if(chillEnd>PowerTick || slowEnd>PowerTick)
                Stamp(mark+new Vector3(0,0,-.32f),StatusInk.Wisp,1.18f,.48f,0);
            if(blindEnd>PowerTick || enfeebleEnd>PowerTick || baneEnd>PowerTick || curseEnd>PowerTick)
                Stamp(mark+new Vector3(0,0,.57f),blindEnd>PowerTick?StatusInk.Sigil:StatusInk.Daze,.41f,.41f,PowerTick*.6f);
        }
        DrawDouble();
        if(boons!=null && VisibleStatus && !Veiled){
            if(HasBoon("foresight"))DrawEyes();
            else{
                var pos=Caster.DrawPos;
                pos.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
                pos+=new Vector3(-.42f,0,.44f+.04f*Mathf.Sin(PowerTick*.05f));
                // Keep one small sign even when a whole party has multiple buffs.
                foreach(var b in boons){
                    if(b==null || !BenefitActive(b))continue;
                    var ink=b.id switch{
                        "feignDeath"=>StatusInk.Down,
                        "flight" or "windWalk" or "levitate" or "longstrider" or "jump"=>StatusInk.Wisp,
                        "heroism" or "crusader" or "flameArrows" or "magicWeapon"=>StatusInk.Sword,
                        "barkskin" or "wardBond" or "shieldFaith" or "sanctuary"=>StatusInk.Armor,
                        "beacon" or "lifeAura" or "aid" or "regenerate"=>StatusInk.Speed,
                        "trueSeeing" or "beastSense" or "mindBlank"=>StatusInk.Sigil,
                        _=>StatusInk.Gold
                    };
                    Stamp(pos,ink,.39f,.44f);
                    break;
                }
            }
        }
        if(motionTrail!=null || Hasted || Surging || StillTime.MovingInTime(Caster))
            DrawMotionTrail();
        if(parent is SummonedPawn { SpiritId:string id })DrawSpiritAura(id);
        if(IsMist && VisibleStatus){
            var mist=Caster.DrawPos;
            mist.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
            float phase=(PowerTick+Caster.thingIDNumber)%360*Mathf.Deg2Rad;
            for(int i=0;i<5;i++){
                float a=phase*2f+i*1.256637f;
                var pos=mist+new Vector3(.38f*Mathf.Cos(a),0,.22f*Mathf.Sin(a)+.1f*Mathf.Sin(a*2f));
                Stamp(pos,StatusInk.Wisp,1.22f,.85f,20f*Mathf.Sin(a));
            }
        }
        if((imagesEnd|guideEnd|silenceEnd|spiritsLeft|bladesLeft|weaponLeft|deathEnd|holyEnd|blessEnd|regenerationTicks)!=0 ||
            spells?.body!=null)DrawPrayers();
        if(((rootEnd|gripEnd|proneEnd)!=0 || Caster.MentalState is CombatMind) && VisibleStatus)
            DrawControl();
        if(TempHP>0 && VisibleStatus){
            var center=Caster.DrawPos;
            center.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
            float phase=PowerTick+Caster.thingIDNumber*17;
            float flash=Mathf.Clamp01((tempFlash-PowerTick)/15f);
            float fraction=TempHP/Mathf.Max(.001f,temporary.maximum);
            float size=2.02f+.028f*Mathf.Sin(.054f*phase)+.12f*flash;
            Stamp(center,StatusInk.Life,size,size,4f*Mathf.Sin(phase*.03f));
            // Each light represents an eighth of the original grant.
            for(int i=0;i<8*fraction;i++){
                float angle=45f*i;
                var gem=center+Vector3Utility.FromAngleFlat(angle)*(.393f*size);
                Stamp(gem,StatusInk.Gold,.19f+.06f*flash,.24f+.08f*flash,angle);
            }
        }
        if(build==null && inspiredUntil==0 && guidedBy==null)return;
        int now = PowerTick;
        bool aura = ProjectsAura || ProjectsGuidance;
        bool boon = inspiredUntil > now || Surging || Guarding || ArmedPrecision;
        if (guidedBy != null)
            foreach (var g in guidedBy)
                if (g.guidedUntil > now && g.Caster.Spawned && g.Caster.Map == Caster.Map && !g.Caster.Downed && g.Active)
                { boon = true; break; }
        if (!boon && heroUntil?.Count > 0)
            foreach (var pair in heroUntil)
                if (pair.Key != C.Barbarian && pair.Value > now) { boon = true; break; }

        bool impaired=Caster.stances?.stunner?.Stunned==true && Active;
        bool speed=Hasted||Surging;
        if (!impaired && !aura && !boon && !Armored && !Shielded && !speed && !Raging) return;
        if (!VisibleStatus || (!Active && !boon)) return;
        Vector3 p = Caster.DrawPos;
        float t = ((now + Caster.thingIDNumber * 17) % 360) * (Mathf.PI / 180f);
        float pulse = Mathf.Sin(t * 3f);
        if (aura)
        {
            var feet = p;
            feet.y = AltitudeLayer.MoteLow.AltitudeFor();
            feet.z -= .28f;
            Stamp(feet, StatusInk.Halo, 1.94f + pulse*.04f, 1.03f);
        }
        p.y = AltitudeLayer.MoteOverheadLow.AltitudeFor();
        if (Armored)
            Stamp(p, StatusInk.Armor, 1.44f + pulse*.04f, 1.62f, pulse*4f);
        if (Shielded)
        {
            float d = 1.74f + pulse*.035f;
            Stamp(p, StatusInk.Shield, d, d, t*Mathf.Rad2Deg);
        }
        if (boon)
            Stamp(p + new Vector3(.4f,0,.44f+.05f*pulse), StatusInk.Gold, .32f, .4f);
        if (impaired)
            for (int i=0; i<3; i++)
            {
                float a = 3f*t + i*2.094395f;
                Stamp(p + new Vector3(.34f*Mathf.Cos(a),0,.58f+.09f*Mathf.Sin(a)),
                    StatusInk.Daze, .21f, .24f, 18f*pulse);
            }
        if (speed || Raging)
            for (int i=0; i<6; i++)
            {
                float age = Mathf.Repeat(t*(9f/(2f*Mathf.PI)) + i*.37f, 1f);
                float side = i%2==0 ? -1f : 1f;
                float scale = Mathf.Sin(age*Mathf.PI);
                var pos = p + new Vector3(side*(.42f+.07f*Mathf.Sin(i+age*4f)),0,age*.85f-.47f);
                if (Raging) Stamp(pos, StatusInk.Rage, .22f*scale, .52f*scale, side*12f);
                if (speed) Stamp(pos + new Vector3(side*.13f,0,-.18f), StatusInk.Speed,
                    .1f*scale, .51f*scale, -side*32f);
            }
    }

    void DrawControl(){
        var p=Caster.DrawPos;
        float wave=Mathf.Sin((PowerTick%360)*.09f);
        p.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        if(rootEnd>PowerTick || gripEnd>PowerTick)
            Stamp(p+new Vector3(0,0,-.26f),rootEnd>PowerTick?StatusInk.Vines:StatusInk.Grip,1.48f,.68f+.05f*wave);
        if(proneEnd>PowerTick)Stamp(p+new Vector3(0,0,.69f),StatusInk.Down,.57f,.4f);
        if(Caster.MentalState is CombatMind mind)
            Stamp(p+new Vector3(0,0,.86f+.05f*wave),mind.Fear?StatusInk.Fear:StatusInk.Charm,.57f,.57f);
    }

    void DrawPrayers()
    {
        if(!VisibleStatus)return;
        float angle=(PowerTick*2+Caster.thingIDNumber)%360;
        var p=Caster.DrawPos;
        p.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        if(spells?.body is Corpse body && body.Spawned && body.Map==Caster.Map && !body.Position.Fogged(body.Map)){
            var center=body.DrawPos;
            center.y=p.y;
            Stamp(center,StatusInk.Halo,2.2f,2.2f,angle*.5f);
            Stamp(center,StatusInk.Gold,.75f,1.4f);
            for(int i=0;i<6;i++)
                Stamp(center+Vector3Utility.FromAngleFlat(angle+60*i)*.85f,StatusInk.Gold,.16f,.34f,angle+60*i);
        }
        if(imagesEnd>PowerTick && images>0){
            float spread=Mathf.SmoothStep(0,1,Mathf.Clamp01((PowerTick-mirrorStart)/22f));
            float orbit=(PowerTick%240)*1.5f+Caster.thingIDNumber%360;
            for(int i=0;i<images;i++){
                float a=orbit+360f*i/images;
                var pos=p+Vector3Utility.FromAngleFlat(a)*(1.26f*spread);
                pos.z+=.06f*Mathf.Sin(a*.05236f);
                if(spread<1)Stamp(pos,StatusInk.Wisp,1.6f,1.1f,a);
                SpellPortrait.Draw(Caster,pos,Caster.Rotation,SpellPortrait.Echo,.77f+.23f*spread);
            }
        }
        if(bladesLeft>0 || spiritsLeft>0 || weaponLeft>0){
            for(int i=0;i<6;i++){
                float a=angle*2+60*i;
                if(bladesLeft>0)Stamp((BladesPlaced?bladeAnchor.ToVector3Shifted():p)+Vector3Utility.FromAngleFlat(a)*1.22f,StatusInk.Sword,.46f,.98f,a+65);
                if(spiritsLeft>0 && i%2==0)Stamp(p+Vector3Utility.FromAngleFlat(-a)*.9f,StatusInk.Gold,.44f,.77f,-a);
            }
            if(weaponLeft>0)Stamp(p+new Vector3(.72f,0,.45f+.13f*Mathf.Sin(angle*Mathf.Deg2Rad)),StatusInk.Sword,.72f,1.24f,32);
        }
        if(deathEnd>PowerTick || holyEnd>PowerTick || blessEnd>PowerTick)
            Stamp(p+new Vector3(0,0,.65f),StatusInk.Halo,.92f,.43f);
        if(Silenced || guideEnd>PowerTick)Stamp(p+new Vector3(0,0,.78f),Silenced?StatusInk.Daze:StatusInk.Gold,.43f,.52f,45);
        if(regenerationTicks>0)Stamp(p+new Vector3(-.42f,0,.44f),StatusInk.Speed,.37f,.54f);
    }

    internal static void DrawBinding(Vector3 p){
        p.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        float spin=GenTicks.TicksGame%360;
        Stamp(p,StatusInk.Sigil,1.85f,1.85f,spin);
        for(int i=0;i<3;i++){
            float angle=spin*2+120*i;
            Stamp(p+Vector3Utility.FromAngleFlat(angle)*.59f,StatusInk.Sickle,.36f,.82f,angle+35);
        }
    }
    internal static void Stamp(Vector3 pos, Material ink, float width, float height, float angle=0f)
    {
        var transform = Matrix4x4.TRS(pos, Quaternion.AngleAxis(angle, Vector3.up), new Vector3(width,1f,height));
        GenDraw.DrawMeshNowOrLater(MeshPool.plane10, transform, ink, false, null);
    }

    // First used on the draw thread. Each spell shares one translucent sprite across all pawns.
    [StaticConstructorOnStartup]
    internal static class StatusInk
    {
        internal static readonly Material Vines=Bake(new Color(.33f,1f,.49f),Binding),
            Grip=Bake(new Color(1f,.68f,.28f),Binding),
            Down=Bake(new Color(1f,.85f,.39f),(x,y)=>Glow(y-Mathf.Abs(x)+.35f,.12f)*Mathf.Clamp01((.85f-Mathf.Abs(x))*9),64),
            Fear=Bake(new Color(1f,.36f,.16f),(x,y)=>Glow(Mathf.Abs(x)-.17f*y-.35f,.11f)*Mathf.Clamp01((.8f-Mathf.Abs(y))*10),64),
            Charm=Bake(new Color(1f,.29f,.68f),(x,y)=>Glow(x*x+Mathf.Pow(y+.25f-.72f*Mathf.Sqrt(Mathf.Abs(x)),2)-.44f,.12f),64);
        static float Binding(float x,float y){
            float curve=.32f*Mathf.Sin(8*x);
            return Glow(Mathf.Abs(y)-Mathf.Abs(curve),.10f)*Mathf.Clamp01(5*(1-x*x));
        }
        internal static readonly Material Armor = Bake(new Color(.56f,.27f,1f), Ward),
            Wisp = Bake(new Color(.47f,.85f,1f),(x,y)=>.56f*Mathf.Max(0f,1-x*x-y*y)*Glow(y-.16f*Mathf.Sin(4*x),.24f),64),
            Sigil = Bake(new Color(.54f,.23f,1f),Seal),
            Sickle = Bake(new Color(.29f,1f,.78f),Blade),
            Sword = Bake(new Color(1f,.82f,.38f), Blade),
            Life = Bake(new Color(.24f,.98f,.65f),LifeBubble),
            Shield = Bake(new Color(.08f,.76f,1f), Bubble),
            Halo = Bake(new Color(1f,.61f,.12f), Seal),
            Gold = Bake(new Color(1f,.72f,.13f), Star,64),
            Daze = Bake(new Color(1f,.33f,.65f), Star,64),
            Rage = Bake(new Color(1f,.21f,.025f), Ember,64),
            Speed = Bake(new Color(.14f,1f,.64f), Star,64),
            Fire = Bake(new Color(1f,.29f,.02f), (x,y) =>
                1.38f*Mathf.Max(0,1-x*x*(1.55f+y)-y*y)+.19f*Glow(x*x+y*y,.4f),64),
            Flash = Bake(new Color(1f,.83f,.28f), Star,64),
            Arc = Bake(new Color(.31f,.67f,1f),(x,y)=>
                (1.38f*Glow(x,.12f)+.42f*Glow(x,.48f))*Mathf.Clamp01((1-Mathf.Abs(y))*9),64);

        internal static Material Bake(Color tint, System.Func<float,float,float> field, int n=128)
        {
            var tex = new Texture2D(n,n,TextureFormat.RGBA32,false);
            var pixels = new Color[n*n];
            for (int j=0; j<n; j++)
                for (int i=0; i<n; i++)
                {
                    float light = field((2*i+1f)/n-1f,(2*j+1f)/n-1f);
                    var c = Color.Lerp(tint,Color.white,Mathf.Clamp01(light-.52f)*.88f);
                    c.a = Mathf.Clamp01(light);
                    pixels[j*n+i] = c;
                }
            tex.SetPixels(pixels);
            tex.Apply(false,true);
            return MaterialPool.MatFrom(tex, ShaderDatabase.Transparent, Color.white);
        }

        static float Glow(float distance, float width)
        {
            float u = distance/width;
            return 1f/(1f+u*u);
        }

        static float Star(float x,float y) =>
            .42f*Glow(x*x+y*y,.14f) + 1.36f*Mathf.Max(0f,1f-Mathf.Abs(x*y)*12f-x*x-y*y);

        static float Ember(float x,float y) =>
            1.62f*Mathf.Max(0f,1f-x*x*(2f+y)-y*y);

        static float Blade(float x,float y)
        {
            float edge=Mathf.Abs(x);
            float width=y>.5f ? (.95f-y)*.42f : .18f;
            if(y>-.43f && y<.95f && edge<width)return .95f;
            if(y<-.39f && y>-.5f && edge<.64f)return 1f;
            if(y<-.42f && y>-.86f && edge<.1f)return .9f;
            return .42f*Glow(edge,.28f)*Mathf.Clamp01((1-Mathf.Abs(y))*5f);
        }

        static float Ward(float x,float y)
        {
            x = Mathf.Abs(x);
            float r = Mathf.Sqrt(x*x+y*y);
            float taper = Mathf.Clamp01((x-.18f)*1.7f);
            float d = r-.746f;
            float jewel = Mathf.Abs(x-.788f)+Mathf.Abs(y)*.57f;
            return taper*(.52f*Glow(d,.102f)+.84f*Glow(d,.023f*taper+.001f)
                +.38f*Glow(d+.095f*taper,.014f)) + 1.24f*Glow(jewel-.066f,.02f)
                +.6f*Glow(jewel,.05f);
        }

        static float LifeBubble(float x,float y)
        {
            float r=Mathf.Sqrt(x*x+y*y);
            float sheen=Glow(r-.72f,.045f)*Mathf.Clamp01((y-x)*1.4f);
            return .64f*Bubble(x,y)+.45f*sheen+.35f*Glow(r-.795f,.015f);
        }

        static float Bubble(float x,float y)
        {
            float r = Mathf.Sqrt(x*x+y*y);
            float d = r-.786f;
            float glint = Mathf.Pow(Mathf.Abs(x*.8f+y*.6f),8f);
            return .54f*Glow(d,.085f)+.52f*Glow(d,.018f)
                +4.6f*glint*Glow(d+.043f,.028f)
                +(d<0f ? .12f*r : 0f);
        }

        static float Seal(float x,float y)
        {
            float r = Mathf.Sqrt(x*x+y*y);
            float a = Mathf.Atan2(y,x);
            // Twelve hollow lozenges set between two fine concentric bands.
            float rune = Mathf.Abs(r-.73f)+.12f*Mathf.Abs(Mathf.Sin(a*6f));
            return .27f*Glow(r-.72f,.18f)+.53f*Glow(r-.832f,.019f)
                +.42f*Glow(r-.632f,.015f)+.97f*Glow(rune-.066f,.02f);
        }
    }
}
