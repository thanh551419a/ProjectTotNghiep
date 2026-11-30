// Night Ticket v0.1.0 — Non-Destructive Figma Screen Builder for screen.inventory (Locked Layout C)
// Builds Screen_Inventory_Vault_LayoutC (3-Position Categorized Lanes + Multi-Recipe Stone Fusion Workbench).

async function main() {
  await figma.loadFontAsync({ family: "Inter", style: "Regular" });
  await figma.loadFontAsync({ family: "Inter", style: "Bold" });

  const frame = figma.createFrame();
  frame.name = "Screen_Inventory_Vault_LayoutC_v0.1.0";
  frame.resize(1366, 768);
  frame.fills = [{ type: "SOLID", color: { r: 0.063, g: 0.071, b: 0.082 } }];

  const hud = figma.createFrame();
  hud.name = "Shared_TopHUD";
  hud.resize(1366, 54);
  hud.fills = [{ type: "SOLID", color: { r: 0.055, g: 0.063, b: 0.078 }, opacity: 0.92 }];
  frame.appendChild(hud);

  const subBar = figma.createFrame();
  subBar.name = "SubBar_InventoryVault";
  subBar.x = 28;
  subBar.y = 64;
  subBar.resize(1310, 46);
  subBar.fills = [];
  frame.appendChild(subBar);

  const titleTxt = figma.createText();
  titleTxt.fontName = { family: "Inter", style: "Bold" };
  titleTxt.fontSize = 14;
  titleTxt.characters = "INVENTORY · STONE VAULT (LAYOUT C — 3-POSITION CATEGORIZED LANES & MULTI-FUSION)";
  titleTxt.fills = [{ type: "SOLID", color: { r: 0.97, g: 0.96, b: 0.93 } }];
  titleTxt.x = 110;
  titleTxt.y = 14;
  subBar.appendChild(titleTxt);

  // Left: 3 Categorized Position Lanes (WS / MB / SET)
  const laneNames = ["Lane_WS_WingSpiker", "Lane_MB_MiddleBlocker", "Lane_S_Setter"];
  laneNames.forEach((name, idx) => {
    const lane = figma.createFrame();
    lane.name = name;
    lane.x = 28;
    lane.y = 122 + idx * 208;
    lane.resize(846, 196);
    lane.cornerRadius = 4;
    lane.fills = [{ type: "SOLID", color: { r: 0.059, g: 0.067, b: 0.078 }, opacity: 0.56 }];
    lane.strokes = [{ type: "SOLID", color: { r: 1, g: 1, b: 1 }, opacity: 0.1 }];
    frame.appendChild(lane);
  });

  // Right: Multi-Recipe Stone Fusion & Compatible Athletes Workbench
  const workbench = figma.createFrame();
  workbench.name = "Right_MultiRecipeFusionWorkbench";
  workbench.x = 892;
  workbench.y = 122;
  workbench.resize(446, 620);
  workbench.cornerRadius = 4;
  workbench.fills = [{ type: "SOLID", color: { r: 0.059, g: 0.067, b: 0.078 }, opacity: 0.58 }];
  workbench.strokes = [{ type: "SOLID", color: { r: 1, g: 1, b: 1 }, opacity: 0.1 }];
  frame.appendChild(workbench);

  figma.currentPage.appendChild(frame);
  figma.viewport.scrollAndZoomIntoView([frame]);
  figma.closePlugin("Created Screen_Inventory_Vault_LayoutC_v0.1.0");
}

main();
