using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Eldren.UIPrototype
{
    /// <summary>
    /// Controlador interativo da cena isolada de protótipo no tema Pearl-Silver &amp; Champagne Gold (referência SAO/Genshin).
    /// </summary>
    public class PrototypeShowcaseController : MonoBehaviour
    {
        public enum ScreenMode { Hud = 0, Dialogue = 1, MenuQuests = 2, MenuBag = 3, MenuCharacter = 4, MainMenu = 5 }

        [Header("Grupos Principais")]
        public CanvasGroup hudGroup;
        public CanvasGroup dialogueGroup;
        public CanvasGroup menuGroup;
        public CanvasGroup mainMenuGroup;
        public CanvasGroup toastGroup;
        public GameObject demoBarRoot;
        public Button[] demoModeButtons;

        [Header("HUD - Status e Barras")]
        public PrototypeSlantedBar hpBar;
        public PrototypeSlantedBar hpGhostBar;
        public PrototypeSlantedBar mpBar;
        public TextMeshProUGUI hpHeaderValueText;
        public TextMeshProUGUI hpValueText;
        public TextMeshProUGUI mpValueText;
        public RectTransform xpFillRect;
        public Button testDamageButton;
        public Button[] hudQuickButtons;

        [Header("HUD - Minimapa e Rastreador")]
        public RectTransform minimapPlayerArrow;
        public Button questTrackerToggle;
        public RectTransform questTrackerChevron;
        public GameObject questTrackerGoalsRoot;
        public TextMeshProUGUI questTrackerTitle;

        [Header("HUD - Hotbar")]
        public Button[] hotbarSlots;
        public Image[] hotbarCooldownFills;
        public TextMeshProUGUI[] hotbarCooldownTexts;
        public Image[] hotbarReadyFlashes;

        [Header("HUD - Chat com Abas Trapezoidais")]
        public Button[] chatTabButtons;
        public RectTransform chatMessagesContent;
        public ScrollRect chatScrollRect;
        public TMP_InputField chatInput;
        public Button chatSendButton;
        public Button chatCollapseButton;
        public GameObject chatBodyRoot;

        [Header("Diálogo & Oferta de Missão")]
        public TextMeshProUGUI dialogueSpeakerText;
        public TextMeshProUGUI dialogueBodyText;
        public TextMeshProUGUI dialogueStepHint;
        public GameObject dialogueRewardStrip;
        public Button dialogueAcceptButton;
        public Button dialogueDeclineButton;
        public Button dialogueNextZoneButton;

        [Header("Menu In-Game (Abas)")]
        public Button[] menuSideTabButtons;
        public RectTransform menuActiveIndicator;
        public TextMeshProUGUI menuHeaderTitle;
        public TextMeshProUGUI menuHeaderSubtitle;
        public Button menuCloseButton;
        public GameObject[] menuTabPages;

        [Header("Menu - Missões Interativas")]
        public Button[] questListButtons;
        public TextMeshProUGUI questDetailTitle;
        public TextMeshProUGUI questDetailRegion;
        public TextMeshProUGUI questDetailSummary;
        public TextMeshProUGUI questDetailGoals;
        public TextMeshProUGUI questDetailRewardLabel;
        public Button questTrackActionBtn;

        [Header("Menu - Inventário Interativo")]
        public Button[] bagSlotButtons;
        public Image bagInspectorIcon;
        public TextMeshProUGUI bagInspectorName;
        public TextMeshProUGUI bagInspectorRarity;
        public TextMeshProUGUI bagInspectorDesc;
        public Button bagUseItemButton;

        [Header("Menu Principal Preview")]
        public Button mainMenuContinueButton;
        public Button mainMenuNewGameButton;
        public Button mainMenuOptionsButton;

        [Header("Toast e Câmera")]
        public TextMeshProUGUI toastTitleText;
        public TextMeshProUGUI toastSubText;
        public Transform showcaseCamera;
        public TMP_FontAsset sharedFont;

        ScreenMode currentMode = ScreenMode.Hud;
        int currentMenuTab = 1;
        int currentChatTab = 0;
        bool trackerCollapsed;
        bool chatCollapsed;

        static readonly Color ColInkDark = new Color(0.14f, 0.19f, 0.25f, 1f);
        static readonly Color ColInkMuted = new Color(0.32f, 0.40f, 0.49f, 1f);
        static readonly Color ColPearlActive = new Color(0.96f, 0.98f, 0.99f, 0.98f);
        static readonly Color ColPearlIdle = new Color(0.79f, 0.84f, 0.89f, 0.94f);
        static readonly Color ColGoldTrim = new Color(0.86f, 0.70f, 0.38f, 1f);

        float currentHp = 108f, maxHp = 120f, ghostHp = 108f;
        float currentMp = 64f, maxMp = 80f;
        readonly float[] skillCooldowns = { 1.2f, 4f, 10f, 7f, 18f };
        readonly float[] skillManaCosts = { 0f, 8f, 20f, 16f, 0f };
        readonly string[] skillNames = { "Corte Duplo", "Cálice da Égide", "Bruma Curativa", "Raio Astral", "Elixir de Mana" };
        readonly float[] skillReadyAt = new float[5];
        readonly bool[] skillWasCooling = new bool[5];

        float toastTimer;
        Vector3 camBasePos;
        Quaternion camBaseRot;

        int dialogueIndex;
        float typewriterChars;
        readonly string[] miraLines =
        {
            "Que bom que você chegou! Os ventos que descem da Floresta dos Sussurros trouxeram ecos inquietos para perto dos muros de Valebruma.",
            "Antes de cruzar a ponte rumo à Mina de Pedraluz, fale com o ferreiro Borin e verifique o aviso na casa do moleiro.",
            "<color=#8C5E1A><b>Oferta de Missão — O Guardião de Musgo</b></color>\nDerrote os ecos na trilha leste e recupere fragmentos de essência para reforçar as lanternas da vila."
        };

        struct QuestEntry
        {
            public string title, region, summary, goals, rewards;
        }

        readonly QuestEntry[] sampleQuests =
        {
            new QuestEntry
            {
                title = "Rostos de Valebruma",
                region = "História · Valebruma · Nv. 1",
                summary = "Mira quer que você conheça os pontos vitais da vila e converse com os artesãos locais antes de partir para as estradas selvagens.",
                goals = "<color=#1E8E48><b>◆ Fale com o ferreiro Borin   (OK)</b></color>\n<color=#222E3C>◇ Encontre a estalagem   <color=#1D8299><b>34m</b></color></color>\n<color=#222E3C>◇ Aviso na casa do moleiro   <color=#1D8299><b>58m</b></color></color>",
                rewards = "+120 XP   ·   +25 Ouro   ·   2x Erva-bruma"
            },
            new QuestEntry
            {
                title = "O Guardião de Musgo",
                region = "Regional · Floresta dos Sussurros · Nv. 3",
                summary = "Os ecos da floresta estão descendo a trilha principal. Reduza o número deles e enfrente a criatura ancestral que os comanda.",
                goals = "<color=#222E3C>◇ Derrote ecos da floresta   <color=#1D8299><b>1/3</b></color></color>\n<color=#222E3C>◇ Enfrente o Guardião de Musgo   <color=#1D8299><b>0/1</b></color></color>",
                rewards = "+240 XP   ·   +60 Ouro   ·   2x Fragmento de Essência"
            },
            new QuestEntry
            {
                title = "Cristais de Pedraluz",
                region = "Regional · Mina de Pedraluz · Nv. 4",
                summary = "Borin precisa de cristais azul-gelo puros que afloram além da ponte do rio para forjar uma lâmina rúnica.",
                goals = "<color=#222E3C>◇ Colete cristais azul-gelo intactos   <color=#1D8299><b>2/3</b></color></color>",
                rewards = "+310 XP   ·   +85 Ouro   ·   Lâmina de Pedraluz"
            }
        };

        public struct BagEntry
        {
            public string name, rarity, desc;
            public Color rarityColor;
            public Sprite icon;
            public int count;
        }

        [HideInInspector] public List<BagEntry> bagEntries = new List<BagEntry>();
        readonly List<(int channel, string formatted)> chatHistory = new List<(int, string)>();

        void Start()
        {
            if (showcaseCamera != null)
            {
                camBasePos = showcaseCamera.position;
                camBaseRot = showcaseCamera.rotation;
            }

            var playerGo = GameObject.Find("Jogador");
            if (playerGo != null)
            {
                var anim = playerGo.GetComponentInChildren<Animator>();
                if (anim != null) anim.SetBool("Grounded", true);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            WireButtons();
            SeedInitialChat();
            ApplyScreenMode(ScreenMode.Hud, true);
            ShowToast("Valebruma - Segura", "Visual Pearl-Silver & Gold aplicado · F1–F6 alterna telas");
        }

        void WireButtons()
        {
            if (demoModeButtons != null)
            {
                for (int i = 0; i < demoModeButtons.Length; i++)
                {
                    int idx = i;
                    if (demoModeButtons[i] != null)
                        demoModeButtons[i].onClick.AddListener(() => ApplyScreenMode((ScreenMode)idx));
                }
            }

            if (testDamageButton != null)
                testDamageButton.onClick.AddListener(SimulateCombatPulse);

            if (hudQuickButtons != null)
            {
                if (hudQuickButtons.Length > 0 && hudQuickButtons[0]) hudQuickButtons[0].onClick.AddListener(() => ApplyScreenMode(ScreenMode.MenuCharacter));
                if (hudQuickButtons.Length > 1 && hudQuickButtons[1]) hudQuickButtons[1].onClick.AddListener(() => ApplyScreenMode(ScreenMode.MenuQuests));
                if (hudQuickButtons.Length > 2 && hudQuickButtons[2]) hudQuickButtons[2].onClick.AddListener(() => ApplyScreenMode(ScreenMode.MenuBag));
            }

            if (questTrackerToggle != null)
                questTrackerToggle.onClick.AddListener(ToggleTracker);

            if (hotbarSlots != null)
            {
                for (int i = 0; i < hotbarSlots.Length; i++)
                {
                    int slotIdx = i;
                    if (hotbarSlots[i] != null)
                        hotbarSlots[i].onClick.AddListener(() => TriggerSkill(slotIdx));
                }
            }

            if (chatTabButtons != null)
            {
                for (int i = 0; i < chatTabButtons.Length; i++)
                {
                    int tabIdx = i;
                    if (chatTabButtons[i] != null)
                        chatTabButtons[i].onClick.AddListener(() => SelectChatTab(tabIdx));
                }
            }

            if (chatSendButton != null)
                chatSendButton.onClick.AddListener(SendCurrentChatMessage);

            if (chatInput != null)
                chatInput.onSubmit.AddListener(_ => SendCurrentChatMessage());

            if (chatCollapseButton != null)
                chatCollapseButton.onClick.AddListener(() =>
                {
                    chatCollapsed = !chatCollapsed;
                    if (chatBodyRoot != null) chatBodyRoot.SetActive(!chatCollapsed);
                });

            if (dialogueNextZoneButton != null)
                dialogueNextZoneButton.onClick.AddListener(AdvanceDialogue);

            if (dialogueAcceptButton != null)
                dialogueAcceptButton.onClick.AddListener(() =>
                {
                    if (questTrackerTitle != null) questTrackerTitle.text = "O Guardião de Musgo";
                    AppendChat(2, "<color=#9A671E><b>[Missão]</b></color> Nova missão aceita: <b>O Guardião de Musgo</b>.");
                    ShowToast("Missão Aceita", "O Guardião de Musgo · Floresta dos Sussurros");
                    ApplyScreenMode(ScreenMode.Hud);
                });

            if (dialogueDeclineButton != null)
                dialogueDeclineButton.onClick.AddListener(() => ApplyScreenMode(ScreenMode.Hud));

            if (menuSideTabButtons != null)
            {
                for (int i = 0; i < menuSideTabButtons.Length; i++)
                {
                    int tabIdx = i;
                    if (menuSideTabButtons[i] != null)
                        menuSideTabButtons[i].onClick.AddListener(() => SelectMenuTab(tabIdx));
                }
            }

            if (menuCloseButton != null)
                menuCloseButton.onClick.AddListener(() => ApplyScreenMode(ScreenMode.Hud));

            if (questListButtons != null)
            {
                for (int i = 0; i < questListButtons.Length; i++)
                {
                    int qIdx = i;
                    if (questListButtons[i] != null)
                        questListButtons[i].onClick.AddListener(() => SelectQuestInMenu(qIdx));
                }
            }

            if (questTrackActionBtn != null)
                questTrackActionBtn.onClick.AddListener(() =>
                {
                    ShowToast("Missão Rastreada", questDetailTitle != null ? questDetailTitle.text : "Missão atualizada");
                    if (questTrackerTitle != null && questDetailTitle != null)
                        questTrackerTitle.text = questDetailTitle.text;
                });

            if (bagSlotButtons != null)
            {
                for (int i = 0; i < bagSlotButtons.Length; i++)
                {
                    int bIdx = i;
                    if (bagSlotButtons[i] != null)
                        bagSlotButtons[i].onClick.AddListener(() => SelectBagSlot(bIdx));
                }
            }

            if (bagUseItemButton != null)
                bagUseItemButton.onClick.AddListener(() =>
                {
                    currentHp = Mathf.Min(maxHp, currentHp + 35f);
                    UpdateBarsImmediate(false);
                    AppendChat(0, $"<color=#1A759F><b>[Sistema]</b></color> Você utilizou <b>{(bagInspectorName ? bagInspectorName.text : "Item")}</b>.");
                    ShowToast("Item Utilizado", "+35 HP recuperados");
                });

            if (mainMenuContinueButton != null)
                mainMenuContinueButton.onClick.AddListener(() => ApplyScreenMode(ScreenMode.Hud));
            if (mainMenuNewGameButton != null)
                mainMenuNewGameButton.onClick.AddListener(() => ApplyScreenMode(ScreenMode.MenuCharacter));
            if (mainMenuOptionsButton != null)
                mainMenuOptionsButton.onClick.AddListener(() =>
                {
                    ApplyScreenMode(ScreenMode.MenuCharacter);
                    SelectMenuTab(4);
                });
        }

        void SeedInitialChat()
        {
            chatHistory.Clear();
            chatHistory.Add((0, "<color=#1A759F><b>[Sistema]</b></color> Bem-vindo a Valebruma."));
            chatHistory.Add((2, "<color=#9A671E><b>[Missão]</b></color> Borin marcou a Mina no mapa."));
            chatHistory.Add((0, "<color=#1E8A46><b>[Mira]</b></color> As lanternas do leste estão acesas!"));
            RebuildChatList();
        }

        public void AppendChat(int channel, string richLine)
        {
            chatHistory.Add((channel, richLine));
            if (chatHistory.Count > 24) chatHistory.RemoveAt(0);
            RebuildChatList();
        }

        void SendCurrentChatMessage()
        {
            if (chatInput == null) return;
            string msg = chatInput.text != null ? chatInput.text.Trim() : "";
            if (string.IsNullOrEmpty(msg)) return;
            chatInput.text = "";
            AppendChat(0, $"<color=#1D6F8A><b>[Kaelen]</b></color> {msg}");
        }

        void SelectChatTab(int tabIdx)
        {
            currentChatTab = tabIdx;
            if (chatTabButtons != null)
            {
                for (int i = 0; i < chatTabButtons.Length; i++)
                {
                    bool active = i == tabIdx;
                    var plate = chatTabButtons[i].GetComponent<PrototypeAngledPlate>();
                    if (plate)
                    {
                        plate.topColor = active ? ColPearlActive : ColPearlIdle;
                        plate.bottomColor = active ? new Color(0.90f, 0.94f, 0.97f, 0.98f) : new Color(0.71f, 0.77f, 0.83f, 0.94f);
                        plate.SetVerticesDirty();
                    }
                    var goldTop = chatTabButtons[i].transform.Find("FrisoOuro")?.GetComponent<Graphic>();
                    if (goldTop) goldTop.enabled = active;
                    var txt = chatTabButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                    if (txt) txt.color = active ? ColInkDark : ColInkMuted;
                }
            }
            RebuildChatList();
        }

        void RebuildChatList()
        {
            if (chatMessagesContent == null || sharedFont == null) return;
            for (int i = chatMessagesContent.childCount - 1; i >= 0; i--)
            {
                var child = chatMessagesContent.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            for (int i = 0; i < chatHistory.Count; i++)
            {
                var entry = chatHistory[i];
                if (currentChatTab == 1 && entry.channel != 1) continue;
                if (currentChatTab == 2 && entry.channel != 2) continue;

                var go = new GameObject("Msg_" + i, typeof(RectTransform), typeof(TextMeshProUGUI));
                go.transform.SetParent(chatMessagesContent, false);
                var tmp = go.GetComponent<TextMeshProUGUI>();
                tmp.font = sharedFont;
                tmp.fontSize = 16f;
                tmp.color = ColInkDark;
                tmp.text = entry.formatted;
                tmp.raycastTarget = false;
                tmp.textWrappingMode = TextWrappingModes.Normal;
            }

            Canvas.ForceUpdateCanvases();
            if (chatScrollRect != null) chatScrollRect.verticalNormalizedPosition = 0f;
        }

        void ToggleTracker()
        {
            trackerCollapsed = !trackerCollapsed;
            if (questTrackerGoalsRoot != null) questTrackerGoalsRoot.SetActive(!trackerCollapsed);
            if (questTrackerChevron != null)
                questTrackerChevron.localRotation = Quaternion.Euler(0f, 0f, trackerCollapsed ? 90f : 180f);
        }

        void SimulateCombatPulse()
        {
            if (currentHp > 45f)
            {
                currentHp = Mathf.Max(28f, currentHp - 34f);
                AppendChat(1, "<color=#B83232><b>[Combate]</b></color> Você sofreu <b>34</b> de dano de <b>Guardião de Musgo</b>.");
                ShowToast("Impacto Recebido", "Observe a barra residual dourada no HP");
            }
            else
            {
                currentHp = maxHp;
                currentMp = maxMp;
                ghostHp = maxHp;
                AppendChat(1, "<color=#1E8A46><b>[Combate]</b></color> Bruma Curativa restaurou totalmente seu HP e MP!");
                ShowToast("Vida Restaurada", "120 / 120 HP");
            }
            UpdateBarsImmediate(false);
        }

        void TriggerSkill(int idx)
        {
            if (idx < 0 || idx >= skillCooldowns.Length) return;
            if (Time.unscaledTime < skillReadyAt[idx]) return;

            float cost = skillManaCosts[idx];
            if (currentMp < cost)
            {
                ShowToast("Mana Insuficiente", $"{skillNames[idx]} requer {cost:0} MP");
                return;
            }

            currentMp = Mathf.Max(0f, currentMp - cost);
            if (idx == 2 || idx == 4)
                currentHp = Mathf.Min(maxHp, currentHp + 32f);

            skillReadyAt[idx] = Time.unscaledTime + skillCooldowns[idx];
            skillWasCooling[idx] = true;
            UpdateBarsImmediate(false);
            AppendChat(1, $"<color=#1A759F><b>[Combate]</b></color> Você usou <b>{skillNames[idx]}</b>!");
        }

        void UpdateBarsImmediate(bool syncGhost)
        {
            if (syncGhost) ghostHp = currentHp;
            int hpInt = Mathf.CeilToInt(currentHp);
            if (hpBar != null) hpBar.Fill = currentHp / maxHp;
            if (hpGhostBar != null) hpGhostBar.Fill = ghostHp / maxHp;
            if (mpBar != null) mpBar.Fill = currentMp / maxMp;
            if (hpHeaderValueText != null) hpHeaderValueText.text = $"{hpInt}/{maxHp:0}";
            if (hpValueText != null) hpValueText.text = $"{hpInt} / {maxHp:0}";
            if (mpValueText != null) mpValueText.text = $"{Mathf.FloorToInt(currentMp)} / {maxMp:0}";
        }

        public void ApplyScreenMode(ScreenMode mode, bool instant = false)
        {
            currentMode = mode;

            SetGroup(hudGroup, mode == ScreenMode.Hud);
            SetGroup(dialogueGroup, mode == ScreenMode.Dialogue);
            bool isInGameMenu = mode == ScreenMode.MenuQuests || mode == ScreenMode.MenuBag || mode == ScreenMode.MenuCharacter;
            SetGroup(menuGroup, isInGameMenu);
            SetGroup(mainMenuGroup, mode == ScreenMode.MainMenu);

            if (mode == ScreenMode.Dialogue)
            {
                dialogueIndex = 0;
                StartDialogueLine(0);
            }
            else if (mode == ScreenMode.MenuCharacter) SelectMenuTab(0);
            else if (mode == ScreenMode.MenuQuests) SelectMenuTab(1);
            else if (mode == ScreenMode.MenuBag) SelectMenuTab(2);

            if (demoModeButtons != null)
            {
                for (int i = 0; i < demoModeButtons.Length; i++)
                {
                    if (demoModeButtons[i] == null) continue;
                    bool active = i == (int)mode;
                    var img = demoModeButtons[i].GetComponent<Image>();
                    if (img) img.color = active ? new Color(0.92f, 0.78f, 0.45f, 0.98f) : ColPearlActive;
                    var border = demoModeButtons[i].transform.Find("Borda")?.GetComponent<Image>();
                    if (border) border.color = active ? new Color(0.65f, 0.48f, 0.16f, 1f) : new Color(0.68f, 0.75f, 0.82f, 0.9f);
                }
            }
        }

        void StartDialogueLine(int idx)
        {
            dialogueIndex = Mathf.Clamp(idx, 0, miraLines.Length - 1);
            bool isOffer = dialogueIndex == miraLines.Length - 1;
            if (dialogueBodyText != null)
            {
                dialogueBodyText.text = miraLines[dialogueIndex];
                dialogueBodyText.maxVisibleCharacters = 0;
                dialogueBodyText.ForceMeshUpdate();
            }
            typewriterChars = 0f;
            if (dialogueRewardStrip != null) dialogueRewardStrip.SetActive(isOffer);
            if (dialogueAcceptButton != null) dialogueAcceptButton.gameObject.SetActive(isOffer);
            if (dialogueDeclineButton != null) dialogueDeclineButton.gameObject.SetActive(isOffer);
            if (dialogueStepHint != null)
                dialogueStepHint.text = isOffer ? "[F] Aceitar   ·   [E] Fechar" : $"[Clique / E] Continuar   ({dialogueIndex + 1}/{miraLines.Length})";
        }

        void AdvanceDialogue()
        {
            if (dialogueBodyText != null && dialogueBodyText.maxVisibleCharacters < dialogueBodyText.textInfo.characterCount)
            {
                dialogueBodyText.maxVisibleCharacters = 99999;
                return;
            }
            if (dialogueIndex < miraLines.Length - 1)
                StartDialogueLine(dialogueIndex + 1);
        }

        public void SelectMenuTab(int tabIdx)
        {
            currentMenuTab = Mathf.Clamp(tabIdx, 0, menuTabPages.Length - 1);
            string[] titles = { "Personagem & Equipamento", "Diário de Missões", "Inventário & Espólios", "Grimório de Habilidades", "Configurações do Sistema" };
            string[] subs = { "Kaelen · Espadachim Nível 3 · Valebruma", "Acompanhe jornadas da história e contratos regionais", "24 espaços da mochila · Clique em um item para inspecionar", "Técnicas de combate e tempos de recarga", "Áudio, câmera e qualidade visual URP" };

            if (menuHeaderTitle != null) menuHeaderTitle.text = titles[currentMenuTab];
            if (menuHeaderSubtitle != null) menuHeaderSubtitle.text = subs[currentMenuTab];

            for (int i = 0; i < menuTabPages.Length; i++)
                if (menuTabPages[i] != null) menuTabPages[i].SetActive(i == currentMenuTab);

            if (menuSideTabButtons != null)
            {
                for (int i = 0; i < menuSideTabButtons.Length; i++)
                {
                    bool active = i == currentMenuTab;
                    var img = menuSideTabButtons[i].GetComponent<Image>();
                    if (img) img.color = active ? ColPearlActive : new Color(0.83f, 0.88f, 0.92f, 0.92f);
                    var b = menuSideTabButtons[i].transform.Find("Borda")?.GetComponent<Image>();
                    if (b) b.color = active ? ColGoldTrim : new Color(0.64f, 0.71f, 0.78f, 0.75f);
                    var bar = menuSideTabButtons[i].transform.Find("BarraAtiva")?.GetComponent<Image>();
                    if (bar) bar.enabled = active;

                    if (active && menuActiveIndicator != null)
                    {
                        var rt = (RectTransform)menuSideTabButtons[i].transform;
                        menuActiveIndicator.anchoredPosition = new Vector2(menuActiveIndicator.anchoredPosition.x, rt.anchoredPosition.y);
                    }
                }
            }

            if (currentMenuTab == 1) SelectQuestInMenu(0);
            if (currentMenuTab == 2) SelectBagSlot(0);
        }

        void SelectQuestInMenu(int idx)
        {
            idx = Mathf.Clamp(idx, 0, sampleQuests.Length - 1);
            var q = sampleQuests[idx];
            if (questDetailTitle) questDetailTitle.text = q.title;
            if (questDetailRegion) questDetailRegion.text = q.region;
            if (questDetailSummary) questDetailSummary.text = q.summary;
            if (questDetailGoals) questDetailGoals.text = q.goals;
            if (questDetailRewardLabel) questDetailRewardLabel.text = q.rewards;

            if (questListButtons != null)
            {
                for (int i = 0; i < questListButtons.Length; i++)
                {
                    if (!questListButtons[i]) continue;
                    bool active = i == idx;
                    var img = questListButtons[i].GetComponent<Image>();
                    if (img) img.color = active ? ColPearlActive : new Color(0.84f, 0.88f, 0.92f, 0.92f);
                    var b = questListButtons[i].transform.Find("Borda")?.GetComponent<Image>();
                    if (b) b.color = active ? ColGoldTrim : new Color(0.66f, 0.73f, 0.80f, 0.75f);
                }
            }
        }

        void SelectBagSlot(int idx)
        {
            if (bagEntries == null || idx < 0 || idx >= bagEntries.Count) return;
            var item = bagEntries[idx];
            if (bagInspectorName) bagInspectorName.text = item.name;
            if (bagInspectorRarity)
            {
                bagInspectorRarity.text = item.rarity;
                bagInspectorRarity.color = item.rarityColor;
            }
            if (bagInspectorDesc) bagInspectorDesc.text = item.desc;
            if (bagInspectorIcon && item.icon)
            {
                bagInspectorIcon.sprite = item.icon;
                bagInspectorIcon.color = item.rarityColor;
            }
        }

        public void ShowToast(string title, string sub)
        {
            if (toastTitleText) toastTitleText.text = title;
            if (toastSubText) toastSubText.text = sub;
            toastTimer = 3.4f;
        }

        static void SetGroup(CanvasGroup g, bool visible)
        {
            if (g == null) return;
            g.alpha = visible ? 1f : 0f;
            g.interactable = visible;
            g.blocksRaycasts = visible;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (showcaseCamera != null)
            {
                float t = Time.unscaledTime;
                showcaseCamera.position = camBasePos + new Vector3(Mathf.Sin(t * 0.35f) * 0.18f, Mathf.Sin(t * 0.6f) * 0.07f, 0f);
                showcaseCamera.rotation = camBaseRot * Quaternion.Euler(Mathf.Sin(t * 0.45f) * 0.35f, Mathf.Sin(t * 0.28f) * 0.8f, 0f);
            }

            if (minimapPlayerArrow != null)
                minimapPlayerArrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 0.4f) * 14f);

            if (ghostHp > currentHp)
            {
                ghostHp = Mathf.MoveTowards(ghostHp, currentHp, dt * 26f);
                if (hpGhostBar != null) hpGhostBar.Fill = ghostHp / maxHp;
            }
            if (currentMp < maxMp)
            {
                currentMp = Mathf.Min(maxMp, currentMp + dt * 2.5f);
                if (mpBar != null) mpBar.Fill = currentMp / maxMp;
                if (mpValueText != null) mpValueText.text = $"{Mathf.FloorToInt(currentMp)} / {maxMp:0}";
            }

            if (hotbarCooldownFills != null)
            {
                for (int i = 0; i < hotbarCooldownFills.Length && i < skillReadyAt.Length; i++)
                {
                    float rem = Mathf.Max(0f, skillReadyAt[i] - Time.unscaledTime);
                    if (hotbarCooldownFills[i])
                        hotbarCooldownFills[i].fillAmount = rem > 0f ? rem / skillCooldowns[i] : 0f;
                    if (hotbarCooldownTexts != null && i < hotbarCooldownTexts.Length && hotbarCooldownTexts[i])
                        hotbarCooldownTexts[i].text = rem <= 0f ? "" : (rem < 1f ? rem.ToString("0.0") : Mathf.CeilToInt(rem).ToString());

                    if (hotbarReadyFlashes != null && i < hotbarReadyFlashes.Length && hotbarReadyFlashes[i])
                    {
                        Color c = hotbarReadyFlashes[i].color;
                        if (skillWasCooling[i] && rem <= 0f) c.a = 0.85f;
                        else c.a = Mathf.MoveTowards(c.a, 0f, dt * 2.6f);
                        hotbarReadyFlashes[i].color = c;
                    }
                    skillWasCooling[i] = rem > 0f;
                }
            }

            if (currentMode == ScreenMode.Dialogue && dialogueBodyText != null)
            {
                if (dialogueBodyText.maxVisibleCharacters < dialogueBodyText.textInfo.characterCount)
                {
                    typewriterChars += dt * 60f;
                    dialogueBodyText.maxVisibleCharacters = Mathf.FloorToInt(typewriterChars);
                }
            }

            if (toastGroup != null)
            {
                if (toastTimer > 0f)
                {
                    toastTimer -= dt;
                    toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, 1f, dt * 6f);
                }
                else
                {
                    toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, 0f, dt * 4f);
                }
            }

            HandleHotkeys();
        }

        void HandleHotkeys()
        {
            var k = Keyboard.current;
            if (k == null) return;
            bool typingChat = chatInput != null && chatInput.isFocused;
            if (typingChat) return;

            if (k.f1Key.wasPressedThisFrame) ApplyScreenMode(ScreenMode.Hud);
            else if (k.f2Key.wasPressedThisFrame) ApplyScreenMode(ScreenMode.Dialogue);
            else if (k.f3Key.wasPressedThisFrame) ApplyScreenMode(ScreenMode.MenuQuests);
            else if (k.f4Key.wasPressedThisFrame) ApplyScreenMode(ScreenMode.MenuBag);
            else if (k.f5Key.wasPressedThisFrame) ApplyScreenMode(ScreenMode.MenuCharacter);
            else if (k.f6Key.wasPressedThisFrame) ApplyScreenMode(ScreenMode.MainMenu);
            else if (k.hKey.wasPressedThisFrame && demoBarRoot != null) demoBarRoot.SetActive(!demoBarRoot.activeSelf);

            if (currentMode == ScreenMode.Hud)
            {
                if (k.digit1Key.wasPressedThisFrame) TriggerSkill(0);
                if (k.digit2Key.wasPressedThisFrame) TriggerSkill(1);
                if (k.digit3Key.wasPressedThisFrame) TriggerSkill(2);
                if (k.digit4Key.wasPressedThisFrame) TriggerSkill(3);
                if (k.qKey.wasPressedThisFrame) TriggerSkill(4);
                if (k.tKey.wasPressedThisFrame) ToggleTracker();
                if (k.gKey.wasPressedThisFrame) SimulateCombatPulse();
                if (k.jKey.wasPressedThisFrame) ApplyScreenMode(ScreenMode.MenuQuests);
                if (k.iKey.wasPressedThisFrame) ApplyScreenMode(ScreenMode.MenuBag);
                if (k.escapeKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame) ApplyScreenMode(ScreenMode.MenuCharacter);
                if (k.enterKey.wasPressedThisFrame && chatInput != null) chatInput.ActivateInputField();
            }
            else if (currentMode == ScreenMode.Dialogue)
            {
                if (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
                {
                    if (dialogueIndex < miraLines.Length - 1) AdvanceDialogue();
                    else ApplyScreenMode(ScreenMode.Hud);
                }
                else if (k.fKey.wasPressedThisFrame && dialogueIndex == miraLines.Length - 1 && dialogueAcceptButton != null)
                {
                    dialogueAcceptButton.onClick.Invoke();
                }
                else if (k.escapeKey.wasPressedThisFrame) ApplyScreenMode(ScreenMode.Hud);
            }
            else
            {
                if (k.escapeKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame) ApplyScreenMode(ScreenMode.Hud);
                else if (k.jKey.wasPressedThisFrame) ApplyScreenMode(currentMode == ScreenMode.MenuQuests ? ScreenMode.Hud : ScreenMode.MenuQuests);
                else if (k.iKey.wasPressedThisFrame) ApplyScreenMode(currentMode == ScreenMode.MenuBag ? ScreenMode.Hud : ScreenMode.MenuBag);
            }
        }
    }
}
