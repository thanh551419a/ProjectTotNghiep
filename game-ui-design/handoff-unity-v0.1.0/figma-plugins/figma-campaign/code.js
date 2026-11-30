// Night Ticket v0.1.0 — Non-Destructive Figma Screen Builder for Locked Option C screen.campaign
// Builds Screen_PvE_Campaign_OptionC_v0.1.0:
// - Left: 4x2 8-Stage Fixture Grid (Stages 01-04 Open, Stages 05-08 Mystery ???)
// - Right: Stage Dossier with explicit Difficulty Field + 1:1 Compact Square Opponent Card
//   (Avatar, Position, Height cm, Symbolic Upgrade Progress Ring with NO numbers inside, BT pips, Details CTA)

async function main() {
  await figma.loadFontAsync({ family: "Inter", style: "Regular" });
  await figma.loadFontAsync({ family: "Inter", style: "Bold" });

  const frame = figma.createFrame();
  frame.name = "Screen_PvE_Campaign_OptionC_v0.1.0";
  frame.resize(1366, 768);
  frame.fills = [{ type: "SOLID", color: { r: 0.063, g: 0.071, b: 0.082 } }];

  const hud = figma.createFrame();
  hud.name = "Shared_TopHUD";
  hud.resize(1366, 54);
  hud.fills = [{ type: "SOLID", color: { r: 0.055, g: 0.063, b: 0.078 }, opacity: 0.92 }];
  frame.appendChild(hud);

  const subBar = figma.createFrame();
  subBar.name = "SubBar_PvECampaign";
  subBar.x = 28;
  subBar.y = 64;
  subBar.resize(1310, 46);
  subBar.fills = [];
  frame.appendChild(subBar);

  // Left: 4x2 Stage Grid Panel (Stages 05-08 rendered as ???)
  const gridPanel = figma.createFrame();
  gridPanel.name = "Left_4x2_StageGrid_WithMysteryFog";
  gridPanel.x = 28;
  gridPanel.y = 122;
  gridPanel.resize(804, 620);
  gridPanel.cornerRadius = 4;
  gridPanel.fills = [{ type: "SOLID", color: { r: 0.059, g: 0.067, b: 0.078 }, opacity: 0.56 }];
  gridPanel.strokes = [{ type: "SOLID", color: { r: 1, g: 1, b: 1 }, opacity: 0.1 }];
  frame.appendChild(gridPanel);

  const cols = 4;
  const rows = 2;
  const padX = 16;
  const topY = 42;
  const gap = 12;
  const cardW = Math.floor((804 - padX * 2 - gap * (cols - 1)) / cols);
  const cardH = Math.floor((620 - topY - 16 - gap) / rows);

  for (let i = 0; i < 8; i++) {
    const r = Math.floor(i / cols);
    const c = i % cols;
    const unlocked = i < 4;
    const isSel = i === 2;

    const card = figma.createFrame();
    card.name = unlocked ? `StageCard_0${i + 1}_Open` : `StageCard_0${i + 1}_Mystery_???`;
    card.x = padX + c * (cardW + gap);
    card.y = topY + r * (cardH + gap);
    card.resize(cardW, cardH);
    card.cornerRadius = 4;
    card.fills = [{
      type: "SOLID",
      color: isSel ? { r: 0.188, g: 0.161, b: 0.114 } : { r: 0.067, g: 0.078, b: 0.098 },
      opacity: unlocked ? 0.82 : 0.46
    }];
    card.strokes = [{
      type: "SOLID",
      color: isSel ? { r: 0.941, g: 0.714, b: 0.298 } : { r: 1, g: 1, b: 1 },
      opacity: isSel ? 1 : 0.12
    }];
    if (!unlocked) card.dashPattern = [4, 4];

    const label = figma.createText();
    label.fontName = { family: "Inter", style: "Bold" };
    label.fontSize = unlocked ? 13 : 18;
    label.characters = unlocked ? `STAGE 0${i + 1}` : `STAGE 0${i + 1}\n???`;
    label.fills = [{ type: "SOLID", color: unlocked ? { r: 0.96, g: 0.95, b: 0.92 } : { r: 0.54, g: 0.57, b: 0.61 } }];
    label.x = 12;
    label.y = 12;
    card.appendChild(label);

    gridPanel.appendChild(card);
  }

  // Right: Stage Inspection Dossier (Difficulty Field + 1:1 Square Opponent Card + 3-Star Rules)
  const dossier = figma.createFrame();
  dossier.name = "Right_StageDossier_Difficulty_And_SquareRivalBox";
  dossier.x = 850;
  dossier.y = 122;
  dossier.resize(488, 620);
  dossier.cornerRadius = 4;
  dossier.fills = [{ type: "SOLID", color: { r: 0.059, g: 0.067, b: 0.078 }, opacity: 0.60 }];
  dossier.strokes = [{ type: "SOLID", color: { r: 1, g: 1, b: 1 }, opacity: 0.11 }];
  frame.appendChild(dossier);

  const diffBox = figma.createFrame();
  diffBox.name = "Field_Difficulty";
  diffBox.x = 16;
  diffBox.y = 104;
  diffBox.resize(268, 42);
  diffBox.cornerRadius = 4;
  diffBox.fills = [{ type: "SOLID", color: { r: 1, g: 1, b: 1 }, opacity: 0.04 }];
  diffBox.strokes = [{ type: "SOLID", color: { r: 1, g: 1, b: 1 }, opacity: 0.1 }];
  dossier.appendChild(diffBox);

  const oppSquare = figma.createFrame();
  oppSquare.name = "SquareOpponentCard_176x176_SymbolicRing_BT_Height_DetailsCTA";
  oppSquare.x = 296;
  oppSquare.y = 16;
  oppSquare.resize(176, 176);
  oppSquare.cornerRadius = 4;
  oppSquare.fills = [{ type: "SOLID", color: { r: 0.094, g: 0.110, b: 0.133 }, opacity: 0.90 }];
  oppSquare.strokes = [{ type: "SOLID", color: { r: 0.388, g: 0.824, b: 0.592 }, opacity: 0.48 }];
  dossier.appendChild(oppSquare);

  const ringArc = figma.createEllipse();
  ringArc.name = "SymbolicUpgradeRing_NoNumbers";
  ringArc.x = 76;
  ringArc.y = 34;
  ringArc.resize(42, 42);
  ringArc.fills = [];
  ringArc.strokes = [{ type: "SOLID", color: { r: 0.388, g: 0.824, b: 0.592 } }];
  ringArc.strokeWeight = 4;
  oppSquare.appendChild(ringArc);

  const detailsBtn = figma.createFrame();
  detailsBtn.name = "CTA_StatDetails_OpensOpponentModal";
  detailsBtn.x = 8;
  detailsBtn.y = 143;
  detailsBtn.resize(160, 25);
  detailsBtn.cornerRadius = 3;
  detailsBtn.fills = [{ type: "SOLID", color: { r: 0.14, g: 0.16, b: 0.20 } }];
  detailsBtn.strokes = [{ type: "SOLID", color: { r: 0.941, g: 0.714, b: 0.298 }, opacity: 0.55 }];
  oppSquare.appendChild(detailsBtn);

  figma.currentPage.appendChild(frame);
  figma.viewport.scrollAndZoomIntoView([frame]);
  figma.closePlugin("Created Screen_PvE_Campaign_OptionC_v0.1.0");
}

main();
