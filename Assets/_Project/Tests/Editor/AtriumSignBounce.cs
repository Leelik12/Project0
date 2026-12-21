using UnityEngine;

/// <summary>Short, shadowless sign sources model diffuse wall/floor bounce; the emissive
/// material is still visible on XR, without depending on HDR bloom to light the room.</summary>
internal static class AtriumSignBounce
{
    internal static void Apply(Transform root)
    {
        var spill=new GameObject("Neon surface bounce").transform;
        spill.SetParent(root,false);

        // Align with FaceSign's real emitting plane; neither the overprint nor the
        // bloom pass can illuminate the floor. Stagger hues down the lane.
        Pool("STEAM / warm glass",new(-.85f,2.63f,10.62f),new(-.96f,.40f,11.64f),
            new(1f,.57f,.24f),10.4f,4.25f,89f);
        Pool("RX 24 / pink glass",new(1.34f,2.80f,11.58f),new(.70f,.56f,12.76f),
            new(1f,.29f,.58f),12.8f,4.35f,91f);
        Pool("SYNAPSE / blue glass",new(-1.43f,2.82f,13.34f),new(-.57f,.47f,14.1f),
            new(.30f,.79f,1f),11.2f,4.50f,94f);
        Pool("EXHAUST / amber strip",new(-.53f,3.43f,15.92f),new(-.32f,.74f,14.76f),
            new(.99f,.64f,.35f),5.4f,4.03f,84f);
        Pool("CELL 24 / pink return",new(8.06f,2.33f,11.76f),new(6.6f,.37f,12.46f),
            new(.95f,.30f,.54f),7.1f,3.74f,81f);

        Pool("ATRIUM / overhead cyan",new(-.13f,6.09f,1.76f),new(-.10f,3.05f,-.58f),
            new(.42f,.83f,1f),15.9f,5.25f,95f);
        Pool("FREIGHT / route B panel",new(1.54f,4.69f,.97f),new(1.1f,2.78f,1.89f),
            new(1f,.62f,.34f),6.2f,3.38f,85f);
        Pool("PROXY / west window",new(-10.04f,4.73f,13.42f),new(-8.66f,3.20f,13.77f),
            new(.97f,.28f,.52f),8.9f,3.80f,93f);
        Pool("RELAY 033 / gallery return",new(-.60f,6.11f,17.25f),new(-4.69f,4.03f,16.05f),
            new(.33f,.76f,1f),12.6f,6.05f,76f);
        Pool("GRID D9 / ramp exit wall",new(-10.04f,4.73f,20.72f),new(-8.79f,3.10f,21.21f),
            new(.96f,.68f,.36f),6.5f,3.60f,78f);

        void Pool(string name,Vector3 position,Vector3 target,Color hue,float energy,float distance,float width)
        {
            var obj=new GameObject(name,typeof(Light));
            obj.transform.SetParent(spill,false);
            obj.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));
            var l=obj.GetComponent<Light>();
            l.type=LightType.Spot;
            l.range=distance;
            l.intensity=energy;
            l.color=hue;
            l.spotAngle=width;
            l.innerSpotAngle=width*.32f;
            l.shadows=LightShadows.None;
        }
    }
}
