using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CampaignRoutePanel
{
    private static readonly Color Ink = new(.9f,.95f,1f);
    private static readonly Color Accent = new(.32f,.92f,.82f);
    private readonly int activeScene;
    private readonly Button high, atrium;
    private readonly TMP_Text status;

    public static bool Attach(Button shopTemplate)
    {
        if (shopTemplate == null || shopTemplate.GetComponentInParent<Canvas>() == null) return false;
        int scene = shopTemplate.gameObject.scene.buildIndex;
        if (!CampaignRoute.CanChoose(scene,GameState.CurrentLevel,ArcadeModes.Active)) return false;
        _ = new CampaignRoutePanel(shopTemplate,scene);
        return true;
    }

    private CampaignRoutePanel(Button template,int scene)
    {
        activeScene=scene;
        // Put it above the existing world-space service board so it inherits the XR raycaster,
        // stays still relative to the world, and doesn't cover medicine or shop controls.
        var go=new GameObject("Campaign route selector",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        go.layer=template.gameObject.layer;
        go.transform.SetParent(template.transform.parent,false);
        var rect=(RectTransform)go.transform;
        rect.anchorMin=rect.anchorMax=rect.pivot=new(.5f,.5f);
        rect.anchoredPosition=new(0,116);
        rect.sizeDelta=new(156,91);
        var backdrop=go.GetComponent<Image>();
        backdrop.color=new(.035f,.055f,.083f,.98f);
        backdrop.raycastTarget=false;

        var font=template.GetComponentInChildren<TMP_Text>(true)?.font;
        Label(rect,font,"ЭТАЖ 03 / МАРШРУТ",new(0,34),new(150,16),10,Accent);
        status=Label(rect,font,"",new(0,18),new(148,18),8,Ink);
        high=MakeChoice(template,rect,"Высотка",new(-38,-13),CampaignBranch.HighFloor);
        atrium=MakeChoice(template,rect,"Атриум",new(38,-13),CampaignBranch.Atrium);
        Label(rect,font,"Дальше: зал К-04 и крыша",new(0,-35),new(148,15),8,Ink);
        Refresh();
    }

    private Button MakeChoice(Button template,Transform parent,string label,Vector2 position,CampaignBranch branch)
    {
        var b=RunHistoryPanel.MakeButton(template.gameObject,parent,label,position,new(72,32));
        b.onClick.AddListener(() => Select(branch));
        return b;
    }

    private void Select(CampaignBranch branch)
    {
        if (!CampaignRoute.CanChoose(activeScene,GameState.CurrentLevel,ArcadeModes.Active)) return;
        int next=CampaignRoute.NextCombatScene(GameState.CurrentLevel,branch);
        if (next<0 || !Application.CanStreamedLevelBeLoaded(next)) return;
        if (GameState.Branch!=branch)
        {
            GameState.Branch=branch;
            // Exit-for-resume still owns the checkpoint. This only records the chosen route.
            GameState.SaveData();
        }
        Refresh();
    }

    private void Refresh()
    {
        var choice=GameState.Branch;
        var highAvailable=Application.CanStreamedLevelBeLoaded(CampaignRoute.HighFloor);
        var atriumAvailable=Application.CanStreamedLevelBeLoaded(GameState.AtriumScene);
        high.interactable=highAvailable;
        atrium.interactable=atriumAvailable;
        Style(high,"Высотка",choice==CampaignBranch.HighFloor);
        Style(atrium,"Атриум",choice==CampaignBranch.Atrium);
        status.text=UiText.Widen(choice switch {
            CampaignBranch.HighFloor when highAvailable => "Высотка выбрана. Войдите в лифт.",
            CampaignBranch.Atrium when atriumAvailable => "Атриум выбран. Войдите в лифт.",
            _ => atriumAvailable ? "Выберите направление, чтобы открыть лифт." : "Атриум недоступен. Выберите высотку."
        });
    }

    private static void Style(Button b,string title,bool selected)
    {
        if (b.targetGraphic != null) b.targetGraphic.color=selected ? Accent : Color.white;
        var text=b.GetComponentInChildren<TMP_Text>(true);
        if (text==null) return;
        text.enableVertexGradient=false;
        text.color=selected ? Accent : Ink;
        text.fontSizeMax=11;
        text.fontSizeMin=6;
        text.enableAutoSizing=true;
        text.raycastTarget=false;
        text.text=UiText.Widen(title);
    }

    private static TMP_Text Label(RectTransform parent,TMP_FontAsset font,string content,Vector2 position,Vector2 size,float fontSize,Color color)
    {
        var text=RunHistoryPanel.SetText("Route text",content,font,parent,position,size,fontSize,color);
        text.gameObject.layer=parent.gameObject.layer;
        text.alignment=TextAlignmentOptions.Center;
        text.enableAutoSizing=true;
        text.fontSizeMin=fontSize*.7f;
        text.fontSizeMax=fontSize;
        return text;
    }
}
