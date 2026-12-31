using System;
using NeoModLoader.General;
using NeoModLoader.General.UI.Prefabs;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MedievalFantasy
{
    /// <summary>Small helpers for building the mod's windows from Unity UI and NML's prefabs.</summary>
    public static class UiKit
    {
        public static readonly Color Gold = new Color(0.95f, 0.78f, 0.35f);
        public static readonly Color Parchment = new Color(0.93f, 0.89f, 0.78f);
        public static readonly Color Muted = new Color(0.72f, 0.70f, 0.66f);

        public static Text Label(Transform pParent, string pText, int pSize, TextAnchor pAnchor, Color pColor, float pWidth, float pHeight)
        {
            GameObject go = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(pParent, false);
            Text text = go.GetComponent<Text>();
            OT.InitializeCommonText(text);
            text.text = pText;
            text.fontSize = pSize;
            text.alignment = pAnchor;
            text.color = pColor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = false;
            LayoutElement layout = go.GetComponent<LayoutElement>();
            layout.preferredWidth = pWidth;
            layout.preferredHeight = pHeight;
            ((RectTransform)go.transform).sizeDelta = new Vector2(pWidth, pHeight);
            return text;
        }

        public static Image Icon(Transform pParent, Sprite pSprite, float pSize)
        {
            GameObject go = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(pParent, false);
            Image image = go.GetComponent<Image>();
            image.sprite = pSprite;
            image.preserveAspect = true;
            image.enabled = pSprite != null;
            LayoutElement layout = go.GetComponent<LayoutElement>();
            layout.preferredWidth = pSize;
            layout.preferredHeight = pSize;
            ((RectTransform)go.transform).sizeDelta = new Vector2(pSize, pSize);
            return image;
        }

        private static readonly System.Collections.Generic.Dictionary<string, string> _keys = new System.Collections.Generic.Dictionary<string, string>();

        /// <summary>
        /// Tooltips look their text up as locale keys, so runtime text is registered under a stable generated key
        /// (otherwise the game logs "missing text" errors and opens its error console).
        /// </summary>
        public static string Key(string pText)
        {
            if (string.IsNullOrEmpty(pText)) return string.Empty;
            string key;
            if (_keys.TryGetValue(pText, out key)) return key;
            key = "mfe_t_" + ((uint)pText.GetHashCode()).ToString("x8");
            _keys[pText] = key;
            try
            {
                LM.Add("en", key, pText);
                LM.AddToCurrentLocale(key, pText);
            }
            catch (Exception e) { MfeLog.Warn("locale key failed: " + e.Message); }
            return key;
        }

        public static TooltipData Tip(string pName, string pDescription)
        {
            TooltipData data = new TooltipData();
            data.tip_name = Key(pName);
            data.tip_description = Key(pDescription);
            return data;
        }

        private static UnityAction Safe(UnityAction pAction)
        {
            // A null listener throws inside Unity's event dispatch and blocks every other listener on the button.
            return pAction ?? (() => { });
        }

        /// <summary>A button showing only an icon, with a hover tooltip.</summary>
        public static SimpleButton IconButton(Transform pParent, Sprite pIcon, float pSize, UnityAction pAction, string pTipName, string pTipDesc)
        {
            SimpleButton button = SimpleButton.Instantiate(pParent, false, "IconButton");
            button.Setup(Safe(pAction), pIcon, null, new Vector2(pSize, pSize), "normal", Tip(pTipName, pTipDesc));
            Fit(button.gameObject, pSize, pSize);
            return button;
        }

        /// <summary>A text button.</summary>
        public static SimpleButton TextButton(Transform pParent, string pText, float pWidth, float pHeight, UnityAction pAction, string pTipName, string pTipDesc)
        {
            SimpleButton button = SimpleButton.Instantiate(pParent, false, "TextButton");
            button.Setup(Safe(pAction), null, pText, new Vector2(pWidth, pHeight), pTipName != null ? "normal" : null, pTipName != null ? Tip(pTipName, pTipDesc) : null);
            Fit(button.gameObject, pWidth, pHeight);
            if (button.Text != null)
            {
                button.Text.fontSize = Math.Min(button.Text.fontSize > 0 ? button.Text.fontSize : 9, 9);
                button.Text.resizeTextForBestFit = true;
                button.Text.resizeTextMinSize = 5;
                button.Text.resizeTextMaxSize = 9;
            }
            return button;
        }

        /// <summary>A list row: icon on the left, label on the right.</summary>
        public static SimpleButton Row(Transform pParent, float pWidth, float pHeight, UnityAction pAction, out Image pIcon, out Text pLabel)
        {
            SimpleButton button = SimpleButton.Instantiate(pParent, false, "Row");
            button.Setup(Safe(pAction), null, " ", new Vector2(pWidth, pHeight), "normal", Tip("Fantasy Realms", " "));
            Fit(button.gameObject, pWidth, pHeight);
            pLabel = button.Text;
            if (pLabel != null)
            {
                pLabel.alignment = TextAnchor.MiddleLeft;
                pLabel.resizeTextForBestFit = true;
                pLabel.resizeTextMinSize = 5;
                pLabel.resizeTextMaxSize = 8;
                RectTransform rt = pLabel.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.offsetMin = new Vector2(pHeight + 2f, 1f);
                rt.offsetMax = new Vector2(-2f, -1f);
            }
            GameObject iconGo = new GameObject("RowIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(button.transform, false);
            RectTransform irt = (RectTransform)iconGo.transform;
            irt.anchorMin = new Vector2(0f, 0.5f);
            irt.anchorMax = new Vector2(0f, 0.5f);
            irt.pivot = new Vector2(0f, 0.5f);
            irt.anchoredPosition = new Vector2(2f, 0f);
            irt.sizeDelta = new Vector2(pHeight - 2f, pHeight - 2f);
            pIcon = iconGo.GetComponent<Image>();
            pIcon.preserveAspect = true;
            return button;
        }

        public static void Fit(GameObject pGo, float pWidth, float pHeight)
        {
            // NML's window layout does not control child sizes: it reads each child's own rect.
            RectTransform rt = pGo.transform as RectTransform;
            if (rt != null) rt.sizeDelta = new Vector2(pWidth, pHeight);
            LayoutElement layout = pGo.GetComponent<LayoutElement>() ?? pGo.AddComponent<LayoutElement>();
            layout.preferredWidth = pWidth;
            layout.preferredHeight = pHeight;
            layout.minWidth = pWidth;
            layout.minHeight = pHeight;
        }

        /// <summary>
        /// Size a window's scroll content to its children. NML's content-size fitter under-measures windows whose
        /// children it does not control, which stops the scroll view short; we measure the laid-out children instead.
        /// </summary>
        public static void FitContent(Transform pContent)
        {
            RectTransform content = pContent as RectTransform;
            if (content == null) return;
            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            if (fitter != null) fitter.enabled = false;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
            float spacing = layout != null ? layout.spacing : 0f;
            float height = layout != null ? layout.padding.top + layout.padding.bottom : 0f;
            int n = 0;
            for (int i = 0; i < content.childCount; i++)
            {
                RectTransform child = content.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeSelf) continue;
                LayoutElement le = child.GetComponent<LayoutElement>();
                if (le != null && le.ignoreLayout) continue;
                height += Mathf.Max(child.rect.height, le != null ? le.preferredHeight : 0f);
                n++;
            }
            height += Mathf.Max(0, n - 1) * spacing;
            content.sizeDelta = new Vector2(content.sizeDelta.x, height);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }

        public static void SetTip(SimpleButton pButton, string pName, string pDescription)
        {
            TipButton tip = pButton.GetComponent<TipButton>();
            if (tip == null) return;
            tip.type = "normal";
            tip.textOnClick = Key(pName);
            tip.textOnClickDescription = Key(pDescription);
        }

        public static Sprite Sprite(string pPath)
        {
            try { return string.IsNullOrEmpty(pPath) ? null : SpriteTextureLoader.getSprite(pPath); }
            catch { return null; }
        }
    }
}
