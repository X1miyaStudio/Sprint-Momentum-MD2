using System;
using System.Collections.Generic;
using NeoRune;
using UE.CoreUObject;
using UE.Dungeons;
using UE.Engine;
using UE.InputCore;
using UE.SlateCore;
using UE.SpicewoodGAS;
using UE.SWCoreGAS;
using UE.SWCoreGameplay;
using UE.UMG;

namespace SprintMomentum;

/// <summary>
/// Multi-style Minecraft Dungeons II stamina & momentum HUD widget supporting 5 distinct designs:
/// 0 = Dungeons Stone (8 beveled segments), 1 = Emerald Crest (smooth notched bar + header),
/// 2 = Soul Runes (6 floating rotated diamond gems), 3 = Compact Pill (minimal micro-bar capsule),
/// 4 = Twin Vertical (bottom-to-top dual hero side gauge).
/// </summary>
public class SprintHudWidget : ScreenWidget
{
    public static int NextDesign;

    const int SegmentCount = 8;
    const float SegWidth = 15f;
    const float SegHeight = 9f;
    const float SegTopHeight = 2f;
    const float SegGap = 2f;
    const float ClassicMomWidth = SegmentCount * SegWidth + (SegmentCount - 1) * SegGap;

    int builtDesign;
    float staminaBarMaxDim;
    float momBarMaxDim;
    bool verticalLayout;

    List<UBorder> segHighlights = new List<UBorder>();
    List<UBorder> segBodies = new List<UBorder>();
    UHorizontalBox? segRow;
    USizeBox? staminaWrapBox;
    USizeBox? staminaFillBox;
    UBorder? staminaTopStrip;
    UBorder? staminaBodyStrip;
    UBorder? accentBar;
    USizeBox? headerGap;
    USizeBox? momentumGap;
    USizeBox? textGap;
    UTextBlock? statusLabel;
    UTextBlock? pctLabel;
    USizeBox? momentumWrapBox;
    USizeBox? momentumFillBox;
    UBorder? momentumFill;
    UBorder? bevelFrame;

    string? lastPctText;
    string? lastStatusText;

    public int BuiltDesign => builtDesign;

    public override void OnInitialized()
    {
        builtDesign = NextDesign;
        var tree = Ui.Tree(this);
        if (tree == null) return;

        if (builtDesign == SprintMath.DesignEmeraldBar)
        {
            BuildEmeraldBar(tree);
        }
        else if (builtDesign == SprintMath.DesignSoulRunes)
        {
            BuildSoulRunes(tree);
        }
        else if (builtDesign == SprintMath.DesignCompactPill)
        {
            BuildCompactPill(tree);
        }
        else if (builtDesign == SprintMath.DesignTwinVertical)
        {
            BuildTwinVertical(tree);
        }
        else
        {
            builtDesign = SprintMath.DesignStoneSegmented;
            BuildStoneSegmented(tree);
        }

        SetVisibility(ESlateVisibility.HitTestInvisible);
    }

    public void ApplyTransformScale(FVector2D anchor, double scale)
    {
        float s = (float)SprintMath.Clamp(scale, 0.5, 2.5);
        SetRenderTransformPivot(anchor);
        SetRenderScale(new FVector2D { X = s, Y = s });
    }

    static UTextBlock? MakeShadowText(UWidgetTree tree, string initial, int size, FLinearColor color)
    {
        var lbl = Ui.Text(tree, initial, size, color);
        if (lbl != null)
        {
            lbl.SetShadowOffset(new FVector2D { X = 1.0, Y = 1.0 });
            lbl.SetShadowColorAndOpacity(Ui.Color(0.02f, 0.025f, 0.04f, 0.96f));
        }
        return lbl;
    }

    void WrapInStoneFrame(UWidgetTree tree, UWidget? content, float innerPad, float innerAlpha)
    {
        var innerPanel = Ui.Panel(tree, content, Ui.Color(0.075f, 0.095f, 0.13f, innerAlpha), innerPad);
        bevelFrame = Ui.Panel(tree, innerPanel, Ui.Color(0.24f, 0.28f, 0.35f, 0.95f), 1f);
        var outerOutline = Ui.Panel(tree, bevelFrame, Ui.Color(0.03f, 0.035f, 0.05f, 0.96f), 2f);
        if (outerOutline != null)
        {
            outerOutline.SetVisibility(ESlateVisibility.HitTestInvisible);
            tree.RootWidget = outerOutline;
        }
    }

    void BuildStoneSegmented(UWidgetTree tree)
    {
        verticalLayout = false;
        momBarMaxDim = ClassicMomWidth;

        var row = Ui.Row(tree);
        var leftCol = Ui.Column(tree);
        if (row == null || leftCol == null) return;

        segRow = Ui.Row(tree);
        if (segRow != null)
        {
            for (int i = 0; i < SegmentCount; i++)
            {
                if (i > 0)
                {
                    var spacer = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
                    if (spacer != null)
                    {
                        spacer.SetWidthOverride(SegGap);
                        segRow.AddChildToHorizontalBox(spacer);
                    }
                }

                var segWrap = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
                var segCol = Ui.Column(tree);
                var topBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
                var topBorder = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
                var bodyBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
                var bodyBorder = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;

                if (segWrap != null && segCol != null && topBox != null && topBorder != null && bodyBox != null && bodyBorder != null)
                {
                    segWrap.SetWidthOverride(SegWidth);
                    segWrap.SetHeightOverride(SegHeight);

                    topBox.SetWidthOverride(SegWidth);
                    topBox.SetHeightOverride(SegTopHeight);
                    topBorder.SetBrushColor(Ui.Color(0.45f, 0.98f, 0.62f, 1.0f));
                    topBox.AddChild(topBorder);
                    segCol.AddChildToVerticalBox(topBox);

                    bodyBox.SetWidthOverride(SegWidth);
                    bodyBox.SetHeightOverride(SegHeight - SegTopHeight);
                    bodyBorder.SetBrushColor(Ui.Color(0.22f, 0.84f, 0.42f, 1.0f));
                    bodyBox.AddChild(bodyBorder);
                    segCol.AddChildToVerticalBox(bodyBox);

                    segWrap.AddChild(segCol);
                    segRow.AddChildToHorizontalBox(segWrap);
                    segHighlights.Add(topBorder);
                    segBodies.Add(bodyBorder);
                }
            }
            leftCol.AddChildToVerticalBox(segRow);
        }

        momentumWrapBox = CreateHorizontalBar(tree, ClassicMomWidth, 3f, out momentumFillBox, out momentumFill);
        if (momentumWrapBox != null)
        {
            momentumGap = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
            if (momentumGap != null)
            {
                momentumGap.SetHeightOverride(3f);
                leftCol.AddChildToVerticalBox(momentumGap);
            }
            leftCol.AddChildToVerticalBox(momentumWrapBox);
        }

        var leftSlot = row.AddChildToHorizontalBox(leftCol);
        leftSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Center);

        textGap = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        if (textGap != null)
        {
            textGap.SetWidthOverride(8f);
            row.AddChildToHorizontalBox(textGap);
        }

        pctLabel = MakeShadowText(tree, "100%", 14, Ui.Color(0.95f, 0.96f, 0.98f, 1.0f));
        if (pctLabel != null)
        {
            pctLabel.SetMinDesiredWidth(40f);
            var labelSlot = row.AddChildToHorizontalBox(pctLabel);
            labelSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Center);
        }

        WrapInStoneFrame(tree, row, 5f, 0.92f);
    }

    void BuildEmeraldBar(UWidgetTree tree)
    {
        verticalLayout = false;
        const float BarW = 176f;
        const float BarH = 10f;
        staminaBarMaxDim = BarW;
        momBarMaxDim = BarW;

        var col = Ui.Column(tree);
        if (col == null) return;

        var headerBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        var headerOverlay = UGameplayStatics.SpawnObject(Unreal.ClassOf<UOverlay>(), tree) as UOverlay;
        if (headerBox != null && headerOverlay != null)
        {
            headerBox.SetWidthOverride(BarW);
            headerOverlay.SetVisibility(ESlateVisibility.HitTestInvisible);
            statusLabel = MakeShadowText(tree, "STAMINA", 11, Ui.Color(0.76f, 0.82f, 0.90f, 0.95f));
            pctLabel = MakeShadowText(tree, "100%", 12, Ui.Color(0.95f, 0.96f, 0.98f, 1.0f));

            if (statusLabel != null)
            {
                var sSlot = headerOverlay.AddChildToOverlay(statusLabel);
                sSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Left);
                sSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Center);
            }
            if (pctLabel != null)
            {
                var pSlot = headerOverlay.AddChildToOverlay(pctLabel);
                pSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Right);
                pSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Center);
            }

            headerBox.AddChild(headerOverlay);
            col.AddChildToVerticalBox(headerBox);
        }

        headerGap = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        if (headerGap != null)
        {
            headerGap.SetHeightOverride(3f);
            col.AddChildToVerticalBox(headerGap);
        }

        staminaWrapBox = CreateTwoToneStaminaBar(tree, BarW, BarH, 3f, true, out staminaFillBox, out staminaTopStrip, out staminaBodyStrip);
        if (staminaWrapBox != null)
        {
            col.AddChildToVerticalBox(staminaWrapBox);
        }

        momentumWrapBox = CreateHorizontalBar(tree, BarW, 3f, out momentumFillBox, out momentumFill);
        if (momentumWrapBox != null)
        {
            momentumGap = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
            if (momentumGap != null)
            {
                momentumGap.SetHeightOverride(3f);
                col.AddChildToVerticalBox(momentumGap);
            }
            col.AddChildToVerticalBox(momentumWrapBox);
        }

        WrapInStoneFrame(tree, col, 6f, 0.92f);
    }

    void BuildSoulRunes(UWidgetTree tree)
    {
        verticalLayout = false;
        const int RuneCount = 6;
        const float CellSize = 18f;
        const float DiamondSize = 12f;
        const float RuneGap = 4f;
        const float TotalW = RuneCount * CellSize + (RuneCount - 1) * RuneGap;
        momBarMaxDim = TotalW - 8f;

        var col = Ui.Column(tree);
        if (col == null) return;

        segRow = Ui.Row(tree);
        if (segRow != null)
        {
            for (int i = 0; i < RuneCount; i++)
            {
                if (i > 0)
                {
                    var spacer = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
                    if (spacer != null)
                    {
                        spacer.SetWidthOverride(RuneGap);
                        segRow.AddChildToHorizontalBox(spacer);
                    }
                }

                var cellBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
                var cellOverlay = UGameplayStatics.SpawnObject(Unreal.ClassOf<UOverlay>(), tree) as UOverlay;
                var diamondBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;

                var core = Ui.Panel(tree, null, Ui.Color(0.22f, 0.88f, 0.56f, 1.0f), 0f);
                var rim = Ui.Panel(tree, core, Ui.Color(0.55f, 1.0f, 0.78f, 1.0f), 1.5f);
                var darkEdge = Ui.Panel(tree, rim, Ui.Color(0.02f, 0.03f, 0.05f, 0.95f), 1.5f);

                if (cellBox != null && cellOverlay != null && diamondBox != null && core != null && rim != null && darkEdge != null)
                {
                    cellBox.SetWidthOverride(CellSize);
                    cellBox.SetHeightOverride(CellSize);

                    diamondBox.SetWidthOverride(DiamondSize);
                    diamondBox.SetHeightOverride(DiamondSize);
                    diamondBox.AddChild(darkEdge);
                    diamondBox.SetRenderTransformPivot(new FVector2D { X = 0.5, Y = 0.5 });
                    diamondBox.SetRenderTransformAngle(45f);

                    var dSlot = cellOverlay.AddChildToOverlay(diamondBox);
                    dSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Center);
                    dSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Center);

                    cellBox.AddChild(cellOverlay);
                    segRow.AddChildToHorizontalBox(cellBox);
                    segHighlights.Add(rim);
                    segBodies.Add(core);
                }
            }
            var rSlot = col.AddChildToVerticalBox(segRow);
            rSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Center);
        }

        momentumWrapBox = CreateHorizontalBar(tree, momBarMaxDim, 2.5f, out momentumFillBox, out momentumFill);
        if (momentumWrapBox != null)
        {
            momentumGap = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
            if (momentumGap != null)
            {
                momentumGap.SetHeightOverride(2f);
                col.AddChildToVerticalBox(momentumGap);
            }
            var mSlot = col.AddChildToVerticalBox(momentumWrapBox);
            mSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Center);
        }

        pctLabel = MakeShadowText(tree, "100%", 12, Ui.Color(0.95f, 0.97f, 1.0f, 0.96f));
        if (pctLabel != null)
        {
            var tSlot = col.AddChildToVerticalBox(pctLabel);
            tSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Center);
        }

        var floatingRoot = Ui.Panel(tree, col, Ui.Color(0f, 0f, 0f, 0f), 2f);
        if (floatingRoot != null)
        {
            floatingRoot.SetVisibility(ESlateVisibility.HitTestInvisible);
            tree.RootWidget = floatingRoot;
        }
    }

    void BuildCompactPill(UWidgetTree tree)
    {
        verticalLayout = false;
        const float BarW = 68f;
        staminaBarMaxDim = BarW;
        momBarMaxDim = BarW;

        var row = Ui.Row(tree);
        if (row == null) return;

        var accentBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        accentBar = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        if (accentBox != null && accentBar != null)
        {
            accentBox.SetWidthOverride(3.5f);
            accentBox.SetHeightOverride(13f);
            accentBar.SetBrushColor(Ui.Color(0.45f, 0.98f, 0.62f, 1.0f));
            accentBox.AddChild(accentBar);
            var aSlot = row.AddChildToHorizontalBox(accentBox);
            aSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Center);
        }

        var g1 = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        if (g1 != null)
        {
            g1.SetWidthOverride(6f);
            row.AddChildToHorizontalBox(g1);
        }

        var midCol = Ui.Column(tree);
        if (midCol != null)
        {
            staminaWrapBox = CreateTwoToneStaminaBar(tree, BarW, 6f, 2f, false, out staminaFillBox, out staminaTopStrip, out staminaBodyStrip);
            if (staminaWrapBox != null) midCol.AddChildToVerticalBox(staminaWrapBox);

            momentumWrapBox = CreateHorizontalBar(tree, BarW, 2f, out momentumFillBox, out momentumFill);
            if (momentumWrapBox != null)
            {
                momentumGap = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
                if (momentumGap != null)
                {
                    momentumGap.SetHeightOverride(2f);
                    midCol.AddChildToVerticalBox(momentumGap);
                }
                midCol.AddChildToVerticalBox(momentumWrapBox);
            }

            var mSlot = row.AddChildToHorizontalBox(midCol);
            mSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Center);
        }

        textGap = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        if (textGap != null)
        {
            textGap.SetWidthOverride(7f);
            row.AddChildToHorizontalBox(textGap);
        }

        pctLabel = MakeShadowText(tree, "100%", 12, Ui.Color(0.95f, 0.96f, 0.98f, 1.0f));
        if (pctLabel != null)
        {
            pctLabel.SetMinDesiredWidth(34f);
            var lSlot = row.AddChildToHorizontalBox(pctLabel);
            lSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Center);
        }

        var inner = Ui.Panel(tree, row, Ui.Color(0.055f, 0.07f, 0.095f, 0.88f), 4f);
        if (inner != null) inner.SetPadding(new FMargin { Left = 6f, Top = 3.5f, Right = 7f, Bottom = 3.5f });
        bevelFrame = Ui.Panel(tree, inner, Ui.Color(0.22f, 0.27f, 0.34f, 0.90f), 1f);
        var outer = Ui.Panel(tree, bevelFrame, Ui.Color(0.02f, 0.025f, 0.04f, 0.94f), 1.5f);
        if (outer != null)
        {
            outer.SetVisibility(ESlateVisibility.HitTestInvisible);
            tree.RootWidget = outer;
        }
    }

    void BuildTwinVertical(UWidgetTree tree)
    {
        verticalLayout = true;
        const float BarH = 64f;
        staminaBarMaxDim = BarH;
        momBarMaxDim = BarH;

        var col = Ui.Column(tree);
        var barsRow = Ui.Row(tree);
        if (col == null || barsRow == null) return;

        staminaWrapBox = CreateVerticalBar(tree, 10f, BarH, out staminaFillBox, out staminaTopStrip, out staminaBodyStrip);
        if (staminaWrapBox != null)
        {
            barsRow.AddChildToHorizontalBox(staminaWrapBox);
        }

        momentumWrapBox = CreateVerticalSingleBar(tree, 4f, BarH, out momentumFillBox, out momentumFill);
        if (momentumWrapBox != null)
        {
            momentumGap = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
            if (momentumGap != null)
            {
                momentumGap.SetWidthOverride(3f);
                barsRow.AddChildToHorizontalBox(momentumGap);
            }
            barsRow.AddChildToHorizontalBox(momentumWrapBox);
        }

        var bSlot = col.AddChildToVerticalBox(barsRow);
        bSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Center);

        var vGap = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        if (vGap != null)
        {
            vGap.SetHeightOverride(3f);
            col.AddChildToVerticalBox(vGap);
        }

        pctLabel = MakeShadowText(tree, "100", 11, Ui.Color(0.95f, 0.96f, 0.98f, 1.0f));
        if (pctLabel != null)
        {
            pctLabel.SetMinDesiredWidth(26f);
            var lSlot = col.AddChildToVerticalBox(pctLabel);
            lSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Center);
        }

        WrapInStoneFrame(tree, col, 4.5f, 0.90f);
    }

    static USizeBox? CreateTwoToneStaminaBar(
        UWidgetTree tree,
        float width,
        float height,
        float topHeight,
        bool addQuartileNotches,
        out USizeBox? fillBox,
        out UBorder? topStrip,
        out UBorder? bodyStrip)
    {
        fillBox = null;
        topStrip = null;
        bodyStrip = null;

        var outer = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        var overlay = UGameplayStatics.SpawnObject(Unreal.ClassOf<UOverlay>(), tree) as UOverlay;
        var bg = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        fillBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        var fillCol = Ui.Column(tree);
        var topBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        topStrip = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        var bodyBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        bodyStrip = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;

        if (outer == null || overlay == null || bg == null || fillBox == null || fillCol == null ||
            topBox == null || topStrip == null || bodyBox == null || bodyStrip == null) return null;

        outer.SetWidthOverride(width);
        outer.SetHeightOverride(height);
        outer.AddChild(overlay);

        bg.SetBrushColor(Ui.Color(0.045f, 0.055f, 0.08f, 0.95f));
        var bgSlot = overlay.AddChildToOverlay(bg);
        bgSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Fill);
        bgSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Fill);

        topBox.SetHeightOverride(topHeight);
        topStrip.SetBrushColor(Ui.Color(0.45f, 0.98f, 0.62f, 1.0f));
        topBox.AddChild(topStrip);
        fillCol.AddChildToVerticalBox(topBox);

        bodyBox.SetHeightOverride(height - topHeight);
        bodyStrip.SetBrushColor(Ui.Color(0.20f, 0.80f, 0.44f, 1.0f));
        bodyBox.AddChild(bodyStrip);
        fillCol.AddChildToVerticalBox(bodyBox);

        fillBox.SetWidthOverride(width);
        fillBox.SetHeightOverride(height);
        fillBox.AddChild(fillCol);

        var fillSlot = overlay.AddChildToOverlay(fillBox);
        fillSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Left);
        fillSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Fill);

        if (addQuartileNotches)
        {
            for (int q = 1; q <= 3; q++)
            {
                var tickBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
                var tick = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
                if (tickBox != null && tick != null)
                {
                    tickBox.SetWidthOverride(1.2f);
                    tickBox.SetHeightOverride(height);
                    tick.SetBrushColor(Ui.Color(0.02f, 0.03f, 0.05f, 0.62f));
                    tickBox.AddChild(tick);
                    var tSlot = overlay.AddChildToOverlay(tickBox);
                    if (tSlot != null)
                    {
                        tSlot.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Left);
                        tSlot.SetVerticalAlignment(EVerticalAlignment.VAlign_Fill);
                        tSlot.SetPadding(new FMargin { Left = width * 0.25f * q, Top = 0f, Right = 0f, Bottom = 0f });
                    }
                }
            }
        }

        return outer;
    }

    static USizeBox? CreateVerticalBar(
        UWidgetTree tree,
        float width,
        float height,
        out USizeBox? fillBox,
        out UBorder? capStrip,
        out UBorder? bodyStrip)
    {
        fillBox = null;
        capStrip = null;
        bodyStrip = null;

        var outer = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        var overlay = UGameplayStatics.SpawnObject(Unreal.ClassOf<UOverlay>(), tree) as UOverlay;
        var bg = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        fillBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        var fillOverlay = UGameplayStatics.SpawnObject(Unreal.ClassOf<UOverlay>(), tree) as UOverlay;
        bodyStrip = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        var capBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        capStrip = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;

        if (outer == null || overlay == null || bg == null || fillBox == null ||
            fillOverlay == null || bodyStrip == null || capBox == null || capStrip == null) return null;

        outer.SetWidthOverride(width);
        outer.SetHeightOverride(height);
        outer.AddChild(overlay);

        bg.SetBrushColor(Ui.Color(0.045f, 0.055f, 0.08f, 0.95f));
        var bgSlot = overlay.AddChildToOverlay(bg);
        bgSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Fill);
        bgSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Fill);

        bodyStrip.SetBrushColor(Ui.Color(0.20f, 0.80f, 0.44f, 1.0f));
        var bSlot = fillOverlay.AddChildToOverlay(bodyStrip);
        bSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Fill);
        bSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Fill);

        capBox.SetWidthOverride(width);
        capBox.SetHeightOverride(2f);
        capStrip.SetBrushColor(Ui.Color(0.48f, 0.98f, 0.72f, 1.0f));
        capBox.AddChild(capStrip);
        var cSlot = fillOverlay.AddChildToOverlay(capBox);
        cSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Fill);
        cSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Top);

        fillBox.SetWidthOverride(width);
        fillBox.SetHeightOverride(height);
        fillBox.AddChild(fillOverlay);

        var fillSlot = overlay.AddChildToOverlay(fillBox);
        fillSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Fill);
        fillSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Bottom);

        return outer;
    }

    static USizeBox? CreateVerticalSingleBar(
        UWidgetTree tree,
        float width,
        float height,
        out USizeBox? fillBox,
        out UBorder? fillBorder)
    {
        fillBox = null;
        fillBorder = null;

        var outer = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        var overlay = UGameplayStatics.SpawnObject(Unreal.ClassOf<UOverlay>(), tree) as UOverlay;
        var bg = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        fillBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        fillBorder = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        if (outer == null || overlay == null || bg == null || fillBox == null || fillBorder == null) return null;

        outer.SetWidthOverride(width);
        outer.SetHeightOverride(height);
        outer.AddChild(overlay);

        bg.SetBrushColor(Ui.Color(0.04f, 0.05f, 0.07f, 0.95f));
        var bgSlot = overlay.AddChildToOverlay(bg);
        bgSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Fill);
        bgSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Fill);

        fillBorder.SetBrushColor(Ui.Color(0.28f, 0.80f, 0.98f, 1.0f));
        fillBox.SetWidthOverride(width);
        fillBox.SetHeightOverride(height);
        fillBox.AddChild(fillBorder);

        var fillSlot = overlay.AddChildToOverlay(fillBox);
        fillSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Fill);
        fillSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Bottom);

        return outer;
    }

    static USizeBox? CreateHorizontalBar(
        UWidgetTree tree,
        float width,
        float height,
        out USizeBox? fillBox,
        out UBorder? fillBorder)
    {
        fillBox = null;
        fillBorder = null;

        var outer = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        var overlay = UGameplayStatics.SpawnObject(Unreal.ClassOf<UOverlay>(), tree) as UOverlay;
        var bg = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        fillBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        fillBorder = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        if (outer == null || overlay == null || bg == null || fillBox == null || fillBorder == null) return null;

        outer.SetWidthOverride(width);
        outer.SetHeightOverride(height);
        outer.AddChild(overlay);

        bg.SetBrushColor(Ui.Color(0.04f, 0.05f, 0.07f, 0.95f));
        var bgSlot = overlay.AddChildToOverlay(bg);
        bgSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Fill);
        bgSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Fill);

        fillBorder.SetBrushColor(Ui.Color(0.24f, 0.78f, 0.98f, 1.0f));
        fillBox.SetWidthOverride(width);
        fillBox.SetHeightOverride(height);
        fillBox.AddChild(fillBorder);

        var fillSlot = overlay.AddChildToOverlay(fillBox);
        fillSlot?.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Left);
        fillSlot?.SetVerticalAlignment(EVerticalAlignment.VAlign_Fill);

        return outer;
    }

    public void UpdateState(SprintState state, int sprintMode, bool ramReady, bool showStaminaBar, bool showMomentumBar)
    {
        FLinearColor bodyCol;
        FLinearColor topCol;

        if (state.Exhausted)
        {
            bodyCol = Ui.Color(0.84f, 0.20f, 0.22f, 1.0f);
            topCol = Ui.Color(1.0f, 0.45f, 0.45f, 1.0f);
        }
        else if (state.Stamina < 0.35 && showStaminaBar)
        {
            bodyCol = Ui.Color(0.92f, 0.56f, 0.14f, 1.0f);
            topCol = Ui.Color(1.0f, 0.80f, 0.36f, 1.0f);
        }
        else if (ramReady)
        {
            bodyCol = Ui.Color(0.92f, 0.68f, 0.16f, 1.0f);
            topCol = Ui.Color(1.0f, 0.88f, 0.42f, 1.0f);
        }
        else if (state.IsSprinting)
        {
            bodyCol = Ui.Color(0.18f, 0.86f, 0.58f, 1.0f);
            topCol = Ui.Color(0.50f, 0.99f, 0.76f, 1.0f);
        }
        else
        {
            bodyCol = Ui.Color(0.20f, 0.74f, 0.40f, 1.0f);
            topCol = Ui.Color(0.42f, 0.90f, 0.58f, 1.0f);
        }

        // 1. Segmented / Diamond Runes designs
        bool showSegs = showStaminaBar || builtDesign == SprintMath.DesignSoulRunes;
        if (segRow != null)
        {
            segRow.SetVisibility(showSegs ? ESlateVisibility.HitTestInvisible : ESlateVisibility.Collapsed);
        }

        if (showSegs && segBodies.Count > 0)
        {
            FLinearColor partialBody = Ui.Color(bodyCol.R * 0.48f, bodyCol.G * 0.48f, bodyCol.B * 0.48f, 0.95f);
            FLinearColor partialTop = Ui.Color(topCol.R * 0.48f, topCol.G * 0.48f, topCol.B * 0.48f, 0.95f);
            FLinearColor emptyBody = Ui.Color(0.06f, 0.075f, 0.10f, 0.92f);
            FLinearColor emptyTop = Ui.Color(0.13f, 0.16f, 0.21f, 0.92f);

            double ratio = showStaminaBar ? state.Stamina : 1.0;
            double filledSegments = ratio * segBodies.Count;
            for (int i = 0; i < segBodies.Count; i++)
            {
                if (filledSegments >= i + 0.85)
                {
                    segBodies[i].SetBrushColor(bodyCol);
                    segHighlights[i].SetBrushColor(topCol);
                }
                else if (filledSegments > i + 0.15)
                {
                    segBodies[i].SetBrushColor(partialBody);
                    segHighlights[i].SetBrushColor(partialTop);
                }
                else
                {
                    segBodies[i].SetBrushColor(emptyBody);
                    segHighlights[i].SetBrushColor(emptyTop);
                }
            }
        }

        // 2. Smooth horizontal / vertical stamina bars (Designs 1, 3, 4)
        if (staminaWrapBox != null)
        {
            staminaWrapBox.SetVisibility(showStaminaBar ? ESlateVisibility.HitTestInvisible : ESlateVisibility.Collapsed);
            if (showStaminaBar && staminaFillBox != null)
            {
                if (state.Stamina <= 0.005)
                {
                    staminaFillBox.SetVisibility(ESlateVisibility.Collapsed);
                }
                else
                {
                    staminaFillBox.SetVisibility(ESlateVisibility.HitTestInvisible);
                    float dim = (float)(staminaBarMaxDim * SprintMath.Clamp(state.Stamina, 0.025, 1.0));
                    if (verticalLayout) staminaFillBox.SetHeightOverride(dim);
                    else staminaFillBox.SetWidthOverride(dim);
                    staminaTopStrip?.SetBrushColor(topCol);
                    staminaBodyStrip?.SetBrushColor(bodyCol);
                }
            }
        }

        if (accentBar != null)
        {
            accentBar.SetBrushColor(topCol);
        }

        if (headerGap != null)
        {
            headerGap.SetVisibility((showStaminaBar || showMomentumBar) ? ESlateVisibility.HitTestInvisible : ESlateVisibility.Collapsed);
        }

        if (momentumGap != null)
        {
            bool hasPrimary = showSegs && segRow != null || (showStaminaBar && staminaWrapBox != null);
            momentumGap.SetVisibility((hasPrimary && showMomentumBar) ? ESlateVisibility.HitTestInvisible : ESlateVisibility.Collapsed);
        }

        if (textGap != null)
        {
            textGap.SetVisibility((showStaminaBar || showMomentumBar) ? ESlateVisibility.HitTestInvisible : ESlateVisibility.Collapsed);
        }

        if (bevelFrame != null)
        {
            bevelFrame.SetBrushColor(ramReady
                ? Ui.Color(0.94f, 0.66f, 0.16f, 1.0f)
                : (state.Exhausted
                    ? Ui.Color(0.72f, 0.22f, 0.24f, 0.96f)
                    : Ui.Color(0.24f, 0.28f, 0.35f, 0.95f)));
        }

        // 3. Header status label (Emerald Crest)
        if (statusLabel != null)
        {
            string stText = SprintMath.GetStatusText(state, sprintMode, ramReady);
            if (stText != lastStatusText)
            {
                statusLabel.SetText(stText);
                lastStatusText = stText;
            }
            statusLabel.SetColorAndOpacity(Ui.SlateColor(ramReady
                ? Ui.Color(1.0f, 0.86f, 0.28f, 1.0f)
                : (state.Exhausted
                    ? Ui.Color(1.0f, 0.42f, 0.42f, 1.0f)
                    : (state.IsSprinting
                        ? Ui.Color(0.55f, 0.98f, 0.78f, 1.0f)
                        : Ui.Color(0.76f, 0.82f, 0.90f, 0.95f)))));
        }

        // 4. Percentage / RAM readout
        if (pctLabel != null)
        {
            bool compact = builtDesign == SprintMath.DesignTwinVertical;
            string nextPct;
            FLinearColor pctCol;

            if (state.Exhausted && showStaminaBar)
            {
                int stamPct = (int)Math.Round(state.Stamina * 100.0);
                nextPct = compact ? $"!{stamPct}" : $"! {stamPct}%";
                pctCol = Ui.Color(1.0f, 0.38f, 0.38f, 1.0f);
            }
            else if (ramReady)
            {
                nextPct = compact ? "RAM" : "RAM!";
                pctCol = Ui.Color(1.0f, 0.84f, 0.24f, 1.0f);
            }
            else if (!showStaminaBar)
            {
                if (showMomentumBar && state.Momentum > 0.01)
                {
                    int momPct = (int)Math.Round(state.Momentum * 100.0);
                    nextPct = compact ? $"{momPct}" : $"{momPct}%";
                    pctCol = Ui.Color(0.45f, 0.86f, 1.0f, 1.0f);
                }
                else
                {
                    nextPct = "INF";
                    pctCol = state.IsSprinting
                        ? Ui.Color(0.55f, 0.98f, 0.78f, 1.0f)
                        : Ui.Color(0.92f, 0.94f, 0.97f, 1.0f);
                }
            }
            else
            {
                int stamPct = (int)Math.Round(state.Stamina * 100.0);
                nextPct = compact ? $"{stamPct}" : $"{stamPct}%";
                pctCol = state.IsSprinting
                    ? Ui.Color(0.55f, 0.98f, 0.78f, 1.0f)
                    : Ui.Color(0.92f, 0.94f, 0.97f, 1.0f);
            }

            if (nextPct != lastPctText)
            {
                pctLabel.SetText(nextPct);
                lastPctText = nextPct;
            }
            pctLabel.SetColorAndOpacity(Ui.SlateColor(pctCol));
        }

        // 5. Momentum bar
        if (momentumWrapBox != null)
        {
            momentumWrapBox.SetVisibility(showMomentumBar ? ESlateVisibility.HitTestInvisible : ESlateVisibility.Collapsed);
        }

        if (momentumFillBox != null && momentumFill != null && showMomentumBar)
        {
            if (state.Momentum <= 0.005)
            {
                momentumFillBox.SetVisibility(ESlateVisibility.Collapsed);
            }
            else
            {
                momentumFillBox.SetVisibility(ESlateVisibility.HitTestInvisible);
                float mDim = (float)(momBarMaxDim * SprintMath.Clamp(state.Momentum, 0.03, 1.0));
                if (verticalLayout) momentumFillBox.SetHeightOverride(mDim);
                else momentumFillBox.SetWidthOverride(mDim);
                momentumFill.SetBrushColor(ramReady
                    ? Ui.Color(0.98f, 0.66f, 0.14f, 1.0f)
                    : Ui.Color(0.28f, 0.80f, 0.98f, 1.0f));
            }
        }
    }
}

[ModSetting.Heading("Sprint Momentum")]
[ModSetting.Toggle("enabled", "Enable Sprint", Default = true, Description = "Turns Sprint Momentum on or off.")]
[ModSetting.Keybind("sprint_key", "Sprint Key", Default = "LeftShift", Description = "Key or gamepad button used to sprint (Hold or Toggle modes).")]
[ModSetting.Select("activation_mode", "Activation Mode", "Hold to Sprint", "Toggle Sprint", "Auto-Sprint")]
[ModSetting.Select("sprint_mode", "Sprint Style", "Instant + Ram (Sharp Start)", "Classic SprintMod (Instant)", "Gradual Ramp + Ram")]
[ModSetting.Heading("Speed & Stamina")]
[ModSetting.Slider("speed_mult", "Sprint Speed Multiplier", Default = 1.65, Min = 1.15, Max = 2.50, Step = 0.05, Description = "Movement speed multiplier while sprinting (1.65 = +65%).")]
[ModSetting.Slider("ramp_seconds", "Ram Charge Time (sec)", Default = 1.4, Min = 0.5, Max = 5.0, Step = 0.25, Description = "Time to charge full ram momentum (also speed ramp time in Gradual mode).")]
[ModSetting.Slider("stamina_drain", "Stamina Drain / sec", Default = 0.16, Min = 0.0, Max = 0.50, Step = 0.02, Description = "Stamina spent per second while sprinting. Set to 0 for infinite sprint.")]
[ModSetting.Slider("stamina_regen", "Stamina Recovery / sec", Default = 0.28, Min = 0.05, Max = 0.80, Step = 0.02, Description = "Stamina recovered per second while not sprinting.")]
[ModSetting.Heading("Momentum Ram")]
[ModSetting.Toggle("ram_enabled", "Ram Enemies at High Momentum", Default = true, Description = "Knock back and damage hostile mobs when running into them at high momentum.")]
[ModSetting.Slider("ram_threshold", "Ram Threshold", Default = 0.55, Min = 0.25, Max = 1.00, Step = 0.05, Description = "Minimum momentum required to ram enemies.")]
[ModSetting.Slider("ram_damage", "Ram Base Damage", Default = 35, Min = 0, Max = 250, Step = 5, Description = "Damage dealt to enemies hit during a momentum ram.")]
[ModSetting.Slider("ram_force", "Ram Knockback Force", Default = 750, Min = 200, Max = 1600, Step = 50, Description = "Knockback impulse applied to rammed enemies.")]
[ModSetting.Heading("HUD")]
[ModSetting.Select("hud_design", "HUD Style", "Dungeons Stone (Segmented)", "Emerald Crest (Smooth Bar)", "Soul Runes (Diamond Gems)", "Compact Pill (Minimal)", "Twin Vertical (Hero Gauge)")]
[ModSetting.Select("hud_mode", "Stamina HUD Visibility", "Always Visible", "Auto (When Sprinting)", "Hidden")]
[ModSetting.Select("hud_position", "HUD Position", "Above Hotbar", "Below Hero (Center)", "Beside Hero (Right)", "Top Center", "Top Left", "Bottom Left", "Bottom Right")]
[ModSetting.Slider("hud_scale", "HUD Scale", Default = 1.0, Min = 0.75, Max = 1.75, Step = 0.05, Description = "Resize the stamina HUD without losing alignment.")]
[ModSetting.Slider("hud_nudge_x", "HUD Horizontal Offset", Default = 0, Min = -600, Max = 600, Step = 10, Description = "Fine-tune horizontal position left (-) or right (+).")]
[ModSetting.Slider("hud_nudge_y", "HUD Vertical Offset", Default = 0, Min = -400, Max = 400, Step = 5, Description = "Fine-tune vertical position up (-) or down (+).")]
[ModSetting.Toggle("above_ui", "Render Above Game HUD", Default = true, Description = "Render above the game's HUD layer so the bottom interface never hides the stamina bar.")]
[ModSetting.Toggle("hide_in_menus", "Auto-Hide in Pause & Cutscenes", Default = true, Description = "Automatically hide the HUD while paused, teleporting, or in cutscenes.")]
public class ModActor : AActor, IModSettings
{
    bool enabled = true;
    FKey sprintKey = new FKey { KeyName = "LeftShift" };
    FKey sprintKeySecondary = new FKey { KeyName = "None" };
    int activationMode = 0; // 0 = Hold, 1 = Toggle, 2 = Auto
    int sprintMode = 0;     // 0 = Instant + Ram, 1 = Classic Instant, 2 = Gradual + Ram
    double speedMult = 1.65;
    double rampSeconds = 1.4;
    double staminaDrain = 0.16;
    double staminaRegen = 0.28;
    bool ramEnabled = true;
    double ramThreshold = 0.55;
    double ramDamage = 35;
    double ramForce = 750;
    int hudDesign = 0;
    int hudMode = 0;
    int hudPosition = 0;
    double hudScale = 1.0;
    double hudNudgeX = 0;
    double hudNudgeY = 0;
    bool aboveUi = true;
    bool hideInMenus = true;

    KeyListener? primaryListener;
    KeyListener? secondaryListener;
    SprintHudWidget? hudWidget;
    bool hudVisible;

    SprintState state;
    bool isMenuLevel;
    bool toggleActive;
    bool primaryHeld;
    bool secondaryHeld;

    APlayerCharacter? trackedPlayer;
    UCharacterMovementComponent? trackedMoveComp;
    float baselineWalkSpeed;
    float unboostedWalkSpeed;
    float lastAppliedWalkSpeed;
    float lastAppliedMultiplier = 1.0f;
    bool speedWasModified;
    bool loggedSpeedOnce;
    bool loggedRamOnce;
    FVector prevLoc;
    bool hasPrevLoc;
    FVector lastMoveDir;
    double ramGraceUntil;

    double nextRamScanTime;
    List<ABaseCharacter> recentMobs = new List<ABaseCharacter>();
    List<double> recentMobUntil = new List<double>();

    protected override void ReceiveBeginPlay()
    {
        state = SprintMath.InitialState();
        isMenuLevel = World.LevelName(this).StartsWith("Menu");
        Log.Write($"SprintMomentum started on level '{World.LevelName(this)}'.");

        if (isMenuLevel) return;

        SetTickableWhenPaused(true);
        ListenToKeys();
    }

    protected override void ReceiveEndPlay(EEndPlayReason EndPlayReason)
    {
        primaryListener?.Stop();
        secondaryListener?.Stop();
        primaryListener = null;
        secondaryListener = null;
        primaryHeld = false;
        secondaryHeld = false;
        RestoreSpeed();
        ClearRamState();
        HideHud();
    }

    public void OnSettingChanged(string id, string value)
    {
        if (id == "enabled") enabled = ModSettings.ToBool(value);
        else if (id == "activation_mode") activationMode = ModSettings.ToInt(value);
        else if (id == "sprint_mode") sprintMode = ModSettings.ToInt(value);
        else if (id == "speed_mult") speedMult = ModSettings.ToNumber(value);
        else if (id == "ramp_seconds") rampSeconds = ModSettings.ToNumber(value);
        else if (id == "stamina_drain") staminaDrain = ModSettings.ToNumber(value);
        else if (id == "stamina_regen") staminaRegen = ModSettings.ToNumber(value);
        else if (id == "ram_enabled") ramEnabled = ModSettings.ToBool(value);
        else if (id == "ram_threshold") ramThreshold = ModSettings.ToNumber(value);
        else if (id == "ram_damage") ramDamage = ModSettings.ToNumber(value);
        else if (id == "ram_force") ramForce = ModSettings.ToNumber(value);
        else if (id == "hud_design") hudDesign = ModSettings.ToInt(value);
        else if (id == "hud_mode") hudMode = ModSettings.ToInt(value);
        else if (id == "hud_position") hudPosition = ModSettings.ToInt(value);
        else if (id == "hud_scale") hudScale = ModSettings.ToNumber(value);
        else if (id == "hud_nudge_x") hudNudgeX = ModSettings.ToNumber(value);
        else if (id == "hud_nudge_y") hudNudgeY = ModSettings.ToNumber(value);
        else if (id == "above_ui") aboveUi = ModSettings.ToBool(value);
        else if (id == "hide_in_menus") hideInMenus = ModSettings.ToBool(value);

        if (!enabled)
        {
            toggleActive = false;
            state = SprintMath.InitialState();
            RestoreSpeed();
            ClearRamState();
            DestroyHudWidget();
            return;
        }

        if (!ramEnabled || sprintMode == SprintMath.ModeClassicInstant)
        {
            ClearRamState();
        }

        if (isMenuLevel) return;

        if (id == "hud_design")
        {
            DestroyHudWidget();
            UpdateHud(false, IsHudBlocked());
        }
        else if (id == "hud_position" || id == "hud_scale" || id == "hud_nudge_x" || id == "hud_nudge_y" || id == "above_ui")
        {
            if (hudVisible)
            {
                HideHud();
            }
            UpdateHud(false, IsHudBlocked());
        }
        else if (id == "enabled" || id == "hud_mode" || id == "hide_in_menus" || id == "stamina_drain" || id == "ram_enabled" || id == "sprint_mode")
        {
            if (staminaDrain <= 0.0001)
            {
                state.Stamina = 1.0;
                state.Exhausted = false;
            }
            if (hudVisible && (id == "stamina_drain" || id == "ram_enabled" || id == "sprint_mode"))
            {
                HideHud();
            }
            UpdateHud(false, IsHudBlocked());
        }
    }

    public void OnKeybindChanged(string id, FKey key, FKey secondaryKey)
    {
        if (id != "sprint_key") return;
        sprintKey = key;
        sprintKeySecondary = secondaryKey;
        if (!isMenuLevel) ListenToKeys();
    }

    public void OnSettingsReset()
    {
        enabled = true;
        sprintKey = new FKey { KeyName = "LeftShift" };
        sprintKeySecondary = new FKey { KeyName = "None" };
        activationMode = 0;
        sprintMode = 0;
        speedMult = 1.65;
        rampSeconds = 1.4;
        staminaDrain = 0.16;
        staminaRegen = 0.28;
        ramEnabled = true;
        ramThreshold = 0.55;
        ramDamage = 35;
        ramForce = 750;
        hudDesign = 0;
        hudMode = 0;
        hudPosition = 0;
        hudScale = 1.0;
        hudNudgeX = 0;
        hudNudgeY = 0;
        aboveUi = true;
        hideInMenus = true;

        toggleActive = false;
        primaryHeld = false;
        secondaryHeld = false;
        state = SprintMath.InitialState();
        RestoreSpeed();
        ClearRamState();
        if (!isMenuLevel)
        {
            ListenToKeys();
            DestroyHudWidget();
            UpdateHud(false, IsHudBlocked());
        }
    }

    void ClearRamState()
    {
        ramGraceUntil = 0.0;
        nextRamScanTime = 0.0;
        recentMobs.Clear();
        recentMobUntil.Clear();
    }

    void ListenToKeys()
    {
        primaryListener?.Stop();
        secondaryListener?.Stop();
        primaryListener = null;
        secondaryListener = null;
        primaryHeld = false;
        secondaryHeld = false;

        if (UKismetInputLibrary.Key_IsValid(sprintKey))
        {
            primaryListener = Input.OnKey(this, sprintKey);
            if (primaryListener != null)
            {
                primaryListener.Pressed += OnPrimaryPressed;
                primaryListener.Released += OnPrimaryReleased;
            }
        }

        if (UKismetInputLibrary.Key_IsValid(sprintKeySecondary))
        {
            secondaryListener = Input.OnKey(this, sprintKeySecondary);
            if (secondaryListener != null)
            {
                secondaryListener.Pressed += OnSecondaryPressed;
                secondaryListener.Released += OnSecondaryReleased;
            }
        }
    }

    void OnPrimaryPressed()
    {
        primaryHeld = true;
        if (activationMode == 1 && enabled) toggleActive = !toggleActive;
    }

    void OnPrimaryReleased() => primaryHeld = false;

    void OnSecondaryPressed()
    {
        secondaryHeld = true;
        if (activationMode == 1 && enabled) toggleActive = !toggleActive;
    }

    void OnSecondaryReleased() => secondaryHeld = false;

    public override void ReceiveTick(float DeltaSeconds)
    {
        if (isMenuLevel || !enabled) return;

        if (UGameplayStatics.IsGamePaused(this))
        {
            if (hideInMenus && hudVisible) HideHud();
            return;
        }

        var player = World.Player(this) as APlayerCharacter;
        var controller = World.PlayerController(this);
        if (player == null || controller == null)
        {
            if (hudVisible) HideHud();
            return;
        }

        var moveComp = player.CharacterMovement;
        if (moveComp == null)
        {
            if (hudVisible) HideHud();
            return;
        }

        // Lazily bind sprint key listeners if PlayerController wasn't ready in ReceiveBeginPlay.
        if ((primaryListener == null && UKismetInputLibrary.Key_IsValid(sprintKey)) ||
            (secondaryListener == null && UKismetInputLibrary.Key_IsValid(sprintKeySecondary)))
        {
            ListenToKeys();
        }

        // Reset movement/sprint/ram state if the player pawn or movement component changed (e.g. respawn).
        if (player != trackedPlayer || moveComp != trackedMoveComp)
        {
            trackedPlayer = player;
            trackedMoveComp = moveComp;
            hasPrevLoc = false;
            speedWasModified = false;
            baselineWalkSpeed = 0f;
            unboostedWalkSpeed = 0f;
            lastAppliedWalkSpeed = 0f;
            lastAppliedMultiplier = 1.0f;
            lastMoveDir = new FVector { X = 0f, Y = 0f, Z = 0f };
            state = SprintMath.InitialState();
            ClearRamState();
        }

        if (primaryHeld && (!UKismetInputLibrary.Key_IsValid(sprintKey) || !controller.IsInputKeyDown(sprintKey))) primaryHeld = false;
        if (secondaryHeld && (!UKismetInputLibrary.Key_IsValid(sprintKeySecondary) || !controller.IsInputKeyDown(sprintKeySecondary))) secondaryHeld = false;

        bool wantsSprint = activationMode == 2
            ? true
            : (activationMode == 1 ? toggleActive : (primaryHeld || secondaryHeld));

        var currLoc = player.K2_GetActorLocation();
        double posSpeed2D = 0.0;
        if (hasPrevLoc && DeltaSeconds > 0.0001f)
        {
            double dx = currLoc.X - prevLoc.X;
            double dy = currLoc.Y - prevLoc.Y;
            posSpeed2D = Math.Sqrt(dx * dx + dy * dy) / DeltaSeconds;
        }
        prevLoc = currLoc;

        var vel = player.GetVelocity();
        double speed2D = Math.Sqrt(vel.X * vel.X + vel.Y * vel.Y);
        if (speed2D > 50.0)
        {
            lastMoveDir = new FVector { X = (float)(vel.X / speed2D), Y = (float)(vel.Y / speed2D), Z = 0f };
        }
        else if (lastMoveDir.X == 0f && lastMoveDir.Y == 0f)
        {
            lastMoveDir = player.GetActorForwardVector();
        }

        var swMove = moveComp as USWMovementComponent;
        bool runningIntoWall = swMove != null && swMove.IsOwnerRunningIntoWall();
        bool isMoving = hasPrevLoc && SprintMath.IsActuallyMoving(speed2D, posSpeed2D, runningIntoWall);
        hasPrevLoc = true;

        state = SprintMath.Step(
            state,
            DeltaSeconds,
            wantsSprint,
            isMoving,
            sprintMode,
            speedMult,
            rampSeconds,
            staminaDrain,
            staminaRegen);

        ApplySpeed(moveComp);

        double now = World.RealTime(this);
        if (recentMobs.Count > 0)
        {
            PruneRecentMobs(now);
        }

        if (state.IsSprinting && state.Momentum >= ramThreshold && speed2D >= 150.0)
        {
            ramGraceUntil = now + 0.18;
        }

        bool ramReady = SprintMath.CanRamWithGrace(state, sprintMode, ramEnabled, ramThreshold, speed2D, now <= ramGraceUntil);
        if (ramReady && now >= nextRamScanTime)
        {
            nextRamScanTime = now + 0.04;
            ProcessMomentumRam(player, now);
        }

        UpdateHud(ramReady, IsHudBlocked());
    }

    void PruneRecentMobs(double now)
    {
        if (!ramEnabled || sprintMode == SprintMath.ModeClassicInstant)
        {
            recentMobs.Clear();
            recentMobUntil.Clear();
            return;
        }

        for (int i = recentMobUntil.Count - 1; i >= 0; i--)
        {
            if (now >= recentMobUntil[i] || recentMobs[i] == null)
            {
                recentMobs.RemoveAt(i);
                recentMobUntil.RemoveAt(i);
            }
        }
    }

    void ApplySpeed(UCharacterMovementComponent moveComp)
    {
        float currentMax = moveComp.MaxWalkSpeed;

        // Respect roots, stuns, and movement locks instead of overwriting them.
        if (currentMax <= 10.0f)
        {
            speedWasModified = false;
            lastAppliedWalkSpeed = 0f;
            lastAppliedMultiplier = 1.0f;
            return;
        }

        if (!speedWasModified)
        {
            unboostedWalkSpeed = currentMax;
            baselineWalkSpeed = currentMax;
        }
        else if (Math.Abs(currentMax - lastAppliedWalkSpeed) > 1.5f)
        {
            baselineWalkSpeed = SprintMath.ResolveBaselineWalkSpeed(
                currentMax,
                speedWasModified,
                baselineWalkSpeed,
                unboostedWalkSpeed,
                lastAppliedWalkSpeed,
                lastAppliedMultiplier);
        }

        if (baselineWalkSpeed <= 10.0f) return;

        if (state.SpeedMultiplier > 1.005)
        {
            float mult = (float)state.SpeedMultiplier;
            float boosted = baselineWalkSpeed * mult;
            moveComp.MaxWalkSpeed = boosted;
            lastAppliedWalkSpeed = boosted;
            lastAppliedMultiplier = mult;
            speedWasModified = true;

            if (!loggedSpeedOnce)
            {
                loggedSpeedOnce = true;
                Log.Write($"Sprint active: baseSpeed={baselineWalkSpeed}, boosted={boosted}");
            }
        }
        else if (speedWasModified)
        {
            moveComp.MaxWalkSpeed = baselineWalkSpeed;
            lastAppliedWalkSpeed = baselineWalkSpeed;
            lastAppliedMultiplier = 1.0f;
            speedWasModified = false;
        }
    }

    void RestoreSpeed()
    {
        if (!speedWasModified || baselineWalkSpeed <= 10.0f) return;
        var player = World.Player(this) as APlayerCharacter;
        var moveComp = player?.CharacterMovement;
        if (moveComp != null && moveComp.MaxWalkSpeed > 10.0f)
        {
            moveComp.MaxWalkSpeed = baselineWalkSpeed;
        }
        lastAppliedWalkSpeed = baselineWalkSpeed;
        lastAppliedMultiplier = 1.0f;
        speedWasModified = false;
    }

    void ProcessMomentumRam(APlayerCharacter player, double now)
    {
        PruneRecentMobs(now);

        var playerLoc = player.K2_GetActorLocation();
        double dirX = lastMoveDir.X;
        double dirY = lastMoveDir.Y;

        var healthAttr = USWCoreGASUtil.GetAttributeChecked(Unreal.ClassOf<UATR_Health>(), "Health");
        var actors = World.FindAll(this, Unreal.ClassOf<ABaseCharacter>());
        bool hitAny = false;

        foreach (var actor in actors)
        {
            var target = actor as ABaseCharacter;
            if (target == null || target == player) continue;
            if (target.IsFriendlyTowards(player)) continue;
            if (!player.IsHostileTowards(target) && target is not AMobCharacter) continue;
            if (!target.IsTargetable()) continue;
            if (IsMobOnCooldown(target)) continue;

            var mobLoc = target.K2_GetActorLocation();
            double dx = mobLoc.X - playerLoc.X;
            double dy = mobLoc.Y - playerLoc.Y;
            double dz = Math.Abs(mobLoc.Z - playerLoc.Z);
            if (dz > 200.0) continue;

            double distSq = dx * dx + dy * dy;
            if (distSq > 185.0 * 185.0 || distSq < 1.0) continue;

            double dist = Math.Sqrt(distSq);
            double toMobX = dx / dist;
            double toMobY = dy / dist;

            // Point-blank contacts (< 95uu) always trigger; slightly further contacts require moving toward target.
            double dot = dirX * toMobX + dirY * toMobY;
            if (dist > 95.0 && dot < -0.35) continue;

            // 1. Knockback via PullCharacter (swept against walls) + LaunchCharacter
            float pullDist = (float)SprintMath.Clamp(ramForce * 0.14, 40.0, 180.0);
            var deltaPull = new FVector
            {
                X = (float)(toMobX * pullDist),
                Y = (float)(toMobY * pullDist),
                Z = 16f,
            };
            var hit = new FHitResult();
            target.PullCharacter(deltaPull, true, hit, ETeleportType.None);

            var knockVel = new FVector
            {
                X = (float)(toMobX * ramForce),
                Y = (float)(toMobY * ramForce),
                Z = 280f,
            };
            target.LaunchCharacter(knockVel, true, true);

            // 2. Apply real GAS Health damage via SWCoreGASUtil
            float prevHp = -1f;
            float newHp = -1f;
            if (ramDamage > 0.5 && target.AbilitySystemComponent != null)
            {
                if (USWCoreGASUtil.TryGetAttributeValueSlow(target.AbilitySystemComponent, "Health", out prevHp) && prevHp > 0f)
                {
                    newHp = prevHp - (float)ramDamage;
                    if (newHp <= 0f)
                    {
                        USWCoreGASUtil.SetNumericAttributeBaseToActor(target, healthAttr, 0f);
                        if (target.IsTargetable()) target.Kill();
                    }
                    else
                    {
                        USWCoreGASUtil.SetNumericAttributeBaseToActor(target, healthAttr, newHp);
                    }
                }
            }

            // 3. Visual hit flash on the struck character
            UDungeonsEffectLibrary.HitFlashOnCharacter(
                target,
                Ui.Color(1.0f, 0.90f, 0.65f, 1.0f),
                0.18f,
                0f,
                (float)UGameplayStatics.GetTimeSeconds(this));

            if (!loggedRamOnce)
            {
                loggedRamOnce = true;
                Log.Write($"Ram hit {UKismetSystemLibrary.GetObjectName(target)}: dist={dist:0}, hp={prevHp:0.0}->{newHp:0.0}");
            }

            recentMobs.Add(target);
            recentMobUntil.Add(now + 0.85);
            hitAny = true;
        }

        if (hitAny)
        {
            Sounds.Play(this, Sounds.ConfirmTag);
            state.Momentum = SprintMath.Clamp(state.Momentum - 0.15, 0.0, 1.0);
            ramGraceUntil = 0.0;
        }
    }

    bool IsMobOnCooldown(ABaseCharacter mob)
    {
        for (int i = 0; i < recentMobs.Count; i++)
        {
            if (recentMobs[i] == mob) return true;
        }
        return false;
    }

    bool IsHudBlocked()
    {
        var player = World.Player(this) as APlayerCharacter;
        var controller = World.PlayerController(this);
        if (player == null || controller == null || player.CharacterMovement == null) return true;
        if (!hideInMenus) return false;
        if (UGameplayStatics.IsGamePaused(this)) return true;
        var gpController = controller as AGameplayPlayerController;
        return gpController != null && (!gpController.IsPlayerInputEnabled() || gpController.IsTeleportListOpen() || gpController.IsInputCapturedByTeleport());
    }

    SprintHudWidget? EnsureHudWidget()
    {
        if (hudWidget != null && hudWidget.BuiltDesign != hudDesign)
        {
            DestroyHudWidget();
        }
        if (hudWidget == null)
        {
            SprintHudWidget.NextDesign = hudDesign;
            hudWidget = Ui.Create(this, Unreal.ClassOf<SprintHudWidget>()) as SprintHudWidget;
        }
        return hudWidget;
    }

    void UpdateHud(bool ramReady, bool blockedByOverlay)
    {
        if (blockedByOverlay || !SprintMath.ShouldShowHud(state, hudMode))
        {
            if (hudVisible) HideHud();
            return;
        }

        var widget = EnsureHudWidget();
        if (widget == null) return;

        bool showMomBar = sprintMode != SprintMath.ModeClassicInstant && ramEnabled;
        widget.UpdateState(state, sprintMode, ramReady, staminaDrain > 0.0001, showMomBar);

        if (!hudVisible) ShowHud();
    }

    void ShowHud()
    {
        var widget = EnsureHudWidget();
        if (widget == null) return;

        SprintMath.GetHudPlacement(hudPosition, hudNudgeX, hudNudgeY, out double ax, out double ay, out double ox, out double oy);
        var anchor = new FVector2D { X = ax, Y = ay };
        var offset = new FVector2D { X = ox, Y = oy };
        int zOrder = aboveUi ? ScreenWidget.AboveGameUI : ScreenWidget.UnderGameUI;

        widget.ApplyTransformScale(anchor, hudScale);
        widget.ShowAt(offset, anchor, zOrder);
        hudVisible = true;
    }

    void HideHud()
    {
        hudWidget?.Hide();
        hudVisible = false;
    }

    void DestroyHudWidget()
    {
        hudWidget?.Hide();
        hudWidget = null;
        hudVisible = false;
    }
}
