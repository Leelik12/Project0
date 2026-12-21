using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MetaLoadoutPanel
{
    private readonly GameObject overlay;
    private readonly Button starterTab, finishTab, mode;
    private readonly Button[] cards = new Button[8];
    private readonly Image[] swatches = new Image[8];
    private bool finishes;
    private static readonly Color Ink = new(.89f,.94f,.99f,1);
    private static readonly Color Accent = new(.37f,.94f,.83f,1);

    public static MetaLoadoutPanel Attach(GameObject main, GameObject template)
    {
        if (main == null || template == null || !template.TryGetComponent<Button>(out _)) return null;
        return new MetaLoadoutPanel(main, template);
    }

    private MetaLoadoutPanel(GameObject main, GameObject template)
    {
        var open = RunHistoryPanel.MakeButton(template, main.transform, "Арсенал", new(0,165), new(370,115));
        overlay = new GameObject("Meta loadout", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        overlay.layer = main.layer;
        overlay.SetActive(false);
        overlay.transform.SetParent(main.transform,false);
        var bounds=(RectTransform)overlay.transform;
        bounds.anchorMin=Vector2.zero; bounds.anchorMax=Vector2.one;
        bounds.offsetMin=bounds.offsetMax=Vector2.zero;
        overlay.GetComponent<Image>().color = new(.024f,.035f,.055f,1);
        var parent = overlay.transform;
        var font = template.GetComponentInChildren<TMP_Text>(true)?.font;
        RunHistoryPanel.SetText("Arsenal header","Арсенал",font,parent,new(-310,397),new(1050,105),80,Accent);
        var back = RunHistoryPanel.MakeButton(template,parent,"Назад",new(672,400),new(314,100));
        back.onClick.AddListener(Close);
        starterTab = RunHistoryPanel.MakeButton(template,parent,"Стартовое оружие",new(-413,257),new(782,100));
        finishTab = RunHistoryPanel.MakeButton(template,parent,"Отделка",new(413,257),new(782,100));
        starterTab.onClick.AddListener(()=>Switch(false));
        finishTab.onClick.AddListener(()=>Switch(true));
        for (int i=0;i<cards.Length;i++)
        {
            int index=i;
            var button=RunHistoryPanel.MakeButton(template,parent,"",new(i%2==0?-413:413,139-108*(i/2)),new(782,96));
            cards[i]=button;
            var swatch=new GameObject("Accent",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            swatch.layer=main.layer;
            swatch.transform.SetParent(button.transform,false);
            var rect=(RectTransform)swatch.transform;
            rect.anchorMin=new(0,.18f); rect.anchorMax=new(0,.82f); rect.pivot=new(0,.5f);
            rect.sizeDelta=new(10,0); rect.anchoredPosition=new(18,0);
            swatches[i]=swatch.GetComponent<Image>(); swatches[i].raycastTarget=false;
            button.onClick.AddListener(()=>Select(index));
        }
        mode=RunHistoryPanel.MakeButton(template,parent,"",new(0,-328),new(1610,94));
        mode.onClick.AddListener(()=>{GameState.SelectedHardcore=!GameState.SelectedHardcore; GameState.SaveData(); Refresh();});
        RunHistoryPanel.SetText("Loadout hint","Выбор действует со следующего нового забега.",font,parent,
            new(0,-454),new(1610,82),39,Ink);
        open.onClick.AddListener(()=>Open(false));
    }

    public void Open(bool showFinishes)
    {
        overlay.SetActive(true); overlay.transform.SetAsLastSibling(); Switch(showFinishes);
    }
    public void Close() => overlay.SetActive(false);
    private void Switch(bool value) { finishes=value; Refresh(); }
    private void Select(int slot)
    {
        var choices = finishes ? MetaCatalog.Finishes : MetaCatalog.Starters;
        if ((uint)slot >= (uint)choices.Length || !MetaCatalog.TrySelect(finishes,choices[slot].Id)) return;
        GameState.SaveData(); Refresh();
    }

    private void Refresh()
    {
        var choices=finishes?MetaCatalog.Finishes:MetaCatalog.Starters;
        int selected=finishes?GameState.SelectedFinish:GameState.SelectedStarter;
        Label(starterTab,"Стартовое оружие",finishes?Ink:Accent,47);
        Label(finishTab,"Отделка",finishes?Accent:Ink,47);
        for(int i=0;i<cards.Length;i++)
        {
            var button=cards[i];
            bool visible=i<choices.Length; button.gameObject.SetActive(visible);
            if(!visible) continue;
            var item=choices[i]; bool have=item.Available, chosen=have && item.Id==selected;
            string state=chosen?"Выбрано":have?"Открыто":"Закрыто";
            string requirement=item.Requirement;
            if(finishes && item.Id==2 && !have) requirement += $" ({GameState.LifetimeHeadshots}/100)";
            Label(button,$"{item.Name}  /  {state}\n<size=75%>{requirement}</size>",chosen?Accent:Ink,41);
            button.interactable=have;
            swatches[i].color=finishes ? WeaponFinish.Swatch(item.Id) : chosen ? Accent : new Color(.22f,.34f,.44f);
        }
        Label(mode,GameState.SelectedHardcore?"Хардкор: вкл.   /   ×2 эдди   /   без продолжения":
            "Хардкор: выкл.   /   ×2 эдди   /   без продолжения",GameState.SelectedHardcore?Accent:Ink,43);
    }

    private static void Label(Button button,string title, Color color, float size)
    {
        var text=button.GetComponentInChildren<TMP_Text>(true); if(!text) return;
        var r=text.rectTransform;
        r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.offsetMin=new(28,0); r.offsetMax=new(-28,0);
        text.alignment=TextAlignmentOptions.Center; text.enableAutoSizing=true;
        text.fontSizeMin=27; text.fontSizeMax=size; text.richText=true;
        text.color=color; text.text=UiText.Widen(title);
    }
}
