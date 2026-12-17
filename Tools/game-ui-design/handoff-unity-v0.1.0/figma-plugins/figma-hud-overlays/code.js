// Night Ticket v0.1.0 — Non-Destructive Figma Builder for In-Match HUD, Pause Menu & Shared Result/System Popups
// Constructs:
// 1. Screen_Match_HUD_v0.1.0 (Scoreboard, Spike km/h + m, Input Trace, Scalable Movement & Action Cluster)
// 2. Board_07_Shared_Popups_And_Result_Overlays_v0.1.0 (PvE Victory 3*, PvE Defeat, PvP Settlement Win/Loss, LevelUp, Confirm, Resource Warning, Pause & Settings)

async function main() {
  await figma.loadFontAsync({ family: "Inter", style: "Regular" });
  await figma.loadFontAsync({ family: "Inter", style: "Bold" });

  // 1. Live In-Match HUD Frame
  const hudFrame = figma.createFrame();
  hudFrame.name = "Screen_Match_HUD_v0.1.0";
  hudFrame.resize(1366, 768);
  hudFrame.fills = [{ type: "SOLID", color: { r: 0.055, g: 0.063, b: 0.078 } }];

  const scoreboard = figma.createFrame();
  scoreboard.name = "TopCenter_BroadcastScoreboard_And_SpikeTelemetry";
  scoreboard.x = 463;
  scoreboard.y = 18;
  scoreboard.resize(440, 82);
  scoreboard.cornerRadius = 4;
  scoreboard.fills = [{ type: "SOLID", color: { r: 0.059, g: 0.067, b: 0.082 }, opacity: 0.78 }];
  scoreboard.strokes = [{ type: "SOLID", color: { r: 0.941, g: 0.714, b: 0.298 }, opacity: 0.65 }];
  hudFrame.appendChild(scoreboard);

  const movePads = figma.createFrame();
  movePads.name = "BottomLeft_ScalableMovementControls";
  movePads.x = 36;
  movePads.y = 596;
  movePads.resize(248, 132);
  movePads.cornerRadius = 4;
  movePads.fills = [{ type: "SOLID", color: { r: 0.08, g: 0.09, b: 0.11 }, opacity: 0.68 }];
  hudFrame.appendChild(movePads);

  const actionCluster = figma.createFrame();
  actionCluster.name = "BottomRight_ActionCluster_Bump_Set_Jump_DedicatedSpike";
  actionCluster.x = 930;
  actionCluster.y = 548;
  actionCluster.resize(400, 184);
  actionCluster.cornerRadius = 4;
  actionCluster.fills = [{ type: "SOLID", color: { r: 0.08, g: 0.09, b: 0.11 }, opacity: 0.68 }];
  hudFrame.appendChild(actionCluster);

  figma.currentPage.appendChild(hudFrame);

  // 2. Shared Overlays & Match Settlement Sheet
  const ovBoard = figma.createFrame();
  ovBoard.name = "Board_07_Shared_Popups_And_Result_Overlays_v0.1.0";
  ovBoard.x = 1420;
  ovBoard.y = 0;
  ovBoard.resize(1860, 1080);
  ovBoard.fills = [{ type: "SOLID", color: { r: 0.047, g: 0.055, b: 0.067 } }];

  const cards = [
    { name: "Overlay_MatchResult_Victory_PvE", x: 40, y: 40, w: 560, h: 460, stroke: { r: 0.941, g: 0.714, b: 0.298 } },
    { name: "Overlay_MatchResult_Defeat_PvE", x: 640, y: 40, w: 560, h: 460, stroke: { r: 0.92, g: 0.44, b: 0.38 } },
    { name: "Overlay_MatchPause_EndGameMenu", x: 1240, y: 40, w: 560, h: 460, stroke: { r: 0.54, g: 0.81, b: 0.97 } },
    { name: "Overlay_MatchResult_PvP_Settlement", x: 40, y: 540, w: 760, h: 490, stroke: { r: 0.388, g: 0.824, b: 0.592 } },
    { name: "Overlays_LevelUp_Confirm_ResourceWarning", x: 840, y: 540, w: 620, h: 490, stroke: { r: 0.941, g: 0.714, b: 0.298 } },
    { name: "Overlay_Settings_Modal", x: 1500, y: 540, w: 320, h: 490, stroke: { r: 1, g: 1, b: 1 } }
  ];

  for (const c of cards) {
    const f = figma.createFrame();
    f.name = c.name;
    f.x = c.x;
    f.y = c.y;
    f.resize(c.w, c.h);
    f.cornerRadius = 6;
    f.fills = [{ type: "SOLID", color: { r: 0.071, g: 0.082, b: 0.102 }, opacity: 0.95 }];
    f.strokes = [{ type: "SOLID", color: c.stroke, opacity: 0.85 }];

    const t = figma.createText();
    t.fontName = { family: "Inter", style: "Bold" };
    t.fontSize = 18;
    t.characters = c.name;
    t.fills = [{ type: "SOLID", color: { r: 0.96, g: 0.95, b: 0.92 } }];
    t.x = 20;
    t.y = 20;
    f.appendChild(t);

    ovBoard.appendChild(f);
  }

  figma.currentPage.appendChild(ovBoard);
  figma.viewport.scrollAndZoomIntoView([hudFrame, ovBoard]);
  figma.closePlugin("Created Screen_Match_HUD_v0.1.0 & Board_07_Shared_Popups_And_Result_Overlays_v0.1.0");
}

main();
