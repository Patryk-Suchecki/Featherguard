#target illustrator

// Draws every weapon and artifact icon as editable vectors in a new document and exports 256 px PNGs to Assets/Art/UI/Equipment.
// Weapons are drawn upright and tilted by TILT; the frame tells the rarity.
var OUT = new File($.fileName).parent.parent.parent.fsName.replace(/\\/g, "/") + "/Assets/Art/UI/Equipment/";
#include "icon_kit.jsx"

var TILT = 38;
var STEEL = "#AEB6BC";
var STEEL_LIGHT = "#E2E8EC";
var WOOD = "#7A5638";
var WOOD_LIGHT = "#A67C52";
var LEATHER = "#5A3A2A";
var GOLD = "#E2B23C";
var AMBER = "#F2A22E";

var ROWS = [
    [["IronSabre", "common", drawIronSabre], ["WolfToothSabre", "uncommon", drawWolfToothSabre], ["HarvestSickle", "rare", drawHarvestSickle], ["BrimstoneAxe", "epic", drawBrimstoneAxe]],
    [["OakCudgel", "common", drawOakCudgel], ["BrambleClub", "uncommon", drawBrambleClub], ["BellMace", "rare", drawBellMace], ["MountainMaul", "epic", drawMountainMaul]],
    [["YewStaff", "common", drawYewStaff], ["WispLantern", "uncommon", drawWispLantern], ["ThunderstoneRod", "rare", drawThunderstoneRod], ["FirebirdWand", "epic", drawFirebirdWand]],
    [["LindenCenser", "common", drawLindenCenser], ["HerbCenser", "uncommon", drawHerbCenser], ["AmberRosary", "rare", drawAmberRosary], ["DeadWaterPhial", "epic", drawDeadWaterPhial]],
    [["ClayAmulet", "common", drawClayAmulet], ["LinenCharm", "common", drawLinenCharm], ["WolfPeltCloak", "uncommon", drawWolfPeltCloak], ["StrawDoll", "uncommon", drawStrawDoll]],
    [["AmberNecklace", "rare", drawAmberNecklace], ["RosettePendant", "rare", drawRosettePendant], ["SerpentRing", "epic", drawSerpentRing], ["KupalaWreath", "epic", drawKupalaWreath]]
];

buildIcons(ROWS, OUT);

// ---------- tilted drawing ----------

function tilt(points) {
    var a = TILT * Math.PI / 180, out = [];
    for (var i = 0; i < points.length; i++)
        out.push([points[i][0] * Math.cos(a) - points[i][1] * Math.sin(a), points[i][0] * Math.sin(a) + points[i][1] * Math.cos(a)]);
    return out;
}

function edge(c, points, fill, width) { return paint(shape(c, tilt(points)), fill, OUTLINE, width || 6); }
function curve(c, points, fill, width) { return paint(smooth(c, tilt(points)), fill, width === 0 ? null : OUTLINE, width || 6); }
function stick(c, points, color, width) { return line(c, tilt(points), color, width); }
function mark(c, points, color, width) { return paint(shape(c, tilt(points), false), null, color, width); }
function ball(c, x, y, r, fill, width) { var p = tilt([[x, y]])[0]; return paint(circle(c, p[0], p[1], r), fill, OUTLINE, width || 5); }

function hilt(c, guard, pommel) {
    stick(c, [[0, 48], [0, 84]], LEATHER, 13);
    mark(c, [[-6, 58], [6, 64]], WOOD_LIGHT, 3);
    mark(c, [[-6, 70], [6, 76]], WOOD_LIGHT, 3);
    stick(c, [[-24, 44], [24, 44]], guard, 10);
    ball(c, 0, 92, 9, pommel);
}

// ---------- Warrior ----------

function drawIronSabre(c) {
    curve(c, [[-10, 40], [-16, -6], [-10, -56], [16, -100], [14, -50], [12, 0], [12, 40]], STEEL);
    mark(c, [[4, 34], [3, -10], [7, -66]], STEEL_LIGHT, 5);
    hilt(c, "#7E8488", "#7E8488");
}

function drawWolfToothSabre(c) {
    for (var i = 0; i < 4; i++) edge(c, [[-12, 20 - i * 24], [-36, 8 - i * 24], [-13, 0 - i * 24]], "#F2EAD2", 4);
    curve(c, [[-10, 40], [-16, -6], [-10, -56], [16, -100], [14, -50], [12, 0], [12, 40]], "#C9BFA6");
    mark(c, [[4, 34], [3, -10], [7, -66]], "#F2EAD2", 5);
    hilt(c, "#7E7A78", "#ABA59D");
}

function drawHarvestSickle(c) {
    curve(c, [[2, 32], [-42, 12], [-62, -32], [-40, -78], [10, -96], [62, -66], [16, -70], [-18, -54], [-28, -26], [-14, 2], [14, 18]], STEEL);
    paint(smooth(c, tilt([[-34, 4], [-52, -32], [-34, -70], [8, -87]]), false), null, STEEL_LIGHT, 5);
    stick(c, [[6, 26], [4, 90]], WOOD, 16);
    mark(c, [[-4, 46], [14, 46]], GOLD, 6);
}

function drawBrimstoneAxe(c) {
    var p = tilt([[34, -50]])[0];
    glow(c, p[0], p[1], 56, "#F28A2E");
    stick(c, [[0, 94], [0, -86]], WOOD, 13);
    curve(c, [[4, -76], [40, -96], [70, -56], [62, -10], [38, 4], [4, -26]], "#4E4A52");
    curve(c, [[46, -90], [70, -56], [62, -10], [52, -8], [56, -50]], "#F28A2E", 4);
    mark(c, [[14, -60], [32, -54], [26, -38], [42, -32]], "#FFD45A", 5);
    ball(c, 0, 94, 8, GOLD);
}

// ---------- Defender ----------

function drawOakCudgel(c) {
    curve(c, [[-9, 94], [-13, 24], [-27, -40], [-22, -84], [0, -98], [22, -84], [27, -40], [13, 24], [9, 94]], WOOD);
    mark(c, [[-10, 10], [-15, -40], [-11, -76]], WOOD_LIGHT, 6);
    ball(c, 9, -50, 7, LEATHER, 4);
    ball(c, 3, -12, 5, LEATHER, 4);
    stick(c, [[-9, 68], [9, 68]], LEATHER, 8);
}

function drawBrambleClub(c) {
    var thorns = [[-24, -70, -46, -82], [-26, -40, -50, -44], [-18, -8, -40, -4], [24, -70, 46, -82], [26, -40, 50, -44], [18, -8, 40, -4]];
    for (var i = 0; i < thorns.length; i++) {
        var t = thorns[i];
        edge(c, [[t[0], t[1] - 9], [t[2], t[3]], [t[0], t[1] + 9]], "#D8C9A8", 4);
    }
    curve(c, [[-9, 94], [-13, 24], [-27, -40], [-22, -84], [0, -98], [22, -84], [27, -40], [13, 24], [9, 94]], "#5C6B3A");
    paint(smooth(c, tilt([[-12, 30], [12, 6], [-18, -24], [20, -52], [-12, -82]]), false), null, "#8FB05A", 7);
    stick(c, [[-9, 68], [9, 68]], LEATHER, 8);
}

function drawBellMace(c) {
    stick(c, [[0, 94], [0, -10]], WOOD, 13);
    ball(c, 0, -2, 10, "#8A6A2A");
    curve(c, [[-42, -10], [-30, -32], [-26, -70], [0, -94], [26, -70], [30, -32], [42, -10], [0, -2]], GOLD);
    paint(smooth(c, tilt([[-20, -26], [-16, -62], [-4, -80]]), false), null, "#FFE9A0", 6);
    mark(c, [[-30, -32], [30, -32]], "#8A6A2A", 5);
    ball(c, 0, 94, 8, GOLD);
}

function drawMountainMaul(c) {
    stick(c, [[0, 94], [0, -20]], WOOD, 15);
    edge(c, [[-56, -80], [-40, -98], [42, -96], [58, -76], [54, -28], [38, -14], [-42, -16], [-56, -34]], "#6E7076", 7);
    edge(c, [[-48, -78], [-36, -90], [36, -88], [28, -70], [-38, -68]], "#9A9CA4", 1);
    mark(c, [[-30, -58], [-10, -44], [-16, -26]], "#9B7BE0", 6);
    mark(c, [[14, -62], [24, -42], [40, -38]], "#9B7BE0", 6);
    ball(c, 0, 94, 8, GOLD);
}

// ---------- Mage ----------

function drawYewStaff(c) {
    line(c, tilt([[0, 94], [-3, 30], [3, -30], [-4, -62], [10, -92], [32, -82], [28, -60], [14, -62]]), WOOD, 13, true);
    mark(c, [[-3, 78], [-4, 34]], WOOD_LIGHT, 4);
    curve(c, [[-4, -24], [-32, -44], [-40, -30], [-24, -14]], "#6E9A4A", 4);
    curve(c, [[2, 12], [28, 0], [36, 14], [20, 24]], "#6E9A4A", 4);
}

function drawWispLantern(c) {
    line(c, [[-52, 88], [-30, 0], [-14, -66], [18, -82], [36, -58]], WOOD, 11, true);
    line(c, [[36, -56], [36, -38]], STEEL, 4);
    glow(c, 36, 2, 56, "#8FE0C8");
    paint(roundRect(c, 36, 2, 56, 64, 14), "#DDF7EE", OUTLINE, 6, 80);
    paint(smooth(c, [[36, -22], [50, 4], [44, 22], [28, 22], [22, 4]]), "#4FD0B0", null);
    paint(circle(c, 36, 10, 8), "#FFFFFF", null);
    paint(roundRect(c, 36, -32, 46, 12, 5), STEEL, OUTLINE, 5);
    paint(roundRect(c, 36, 36, 50, 12, 5), STEEL, OUTLINE, 5);
}

function drawThunderstoneRod(c) {
    var p = tilt([[0, -62]])[0];
    glow(c, p[0], p[1], 52, "#7FA8FF");
    stick(c, [[0, 94], [0, -30]], "#4A4F66", 12);
    edge(c, [[0, -104], [26, -72], [18, -34], [-18, -34], [-26, -72]], "#5C78D8");
    edge(c, [[0, -96], [4, -70], [-4, -42], [-16, -42], [-20, -70]], "#A9BCF5", 1);
    edge(c, [[8, -90], [-9, -64], [2, -62], [-5, -40], [14, -68], [3, -70]], "#FFE14A", 3);
    stick(c, [[-18, -28], [18, -28]], GOLD, 9);
}

function drawFirebirdWand(c) {
    var p = tilt([[0, -48]])[0];
    glow(c, p[0], p[1], 62, "#FFB347");
    stick(c, [[0, 92], [0, 4]], LEATHER, 11);
    curve(c, [[0, 14], [-28, -14], [-30, -56], [4, -104], [30, -56], [26, -14]], "#E8552A");
    curve(c, [[0, 2], [-16, -18], [-14, -50], [4, -82], [16, -48], [14, -16]], "#FFB347", 1);
    ball(c, 0, -32, 9, "#3F86E0", 4);
    stick(c, [[-13, 14], [13, 14]], GOLD, 8);
}

// ---------- Support ----------

function censer(c, metal, light) {
    line(c, [[0, -86], [-40, 8]], GOLD, 4);
    line(c, [[0, -86], [40, 8]], GOLD, 4);
    paint(circle(c, 0, -88, 10), null, GOLD, 6);
    paint(smooth(c, [[-46, 14], [46, 14], [34, 58], [0, 74], [-34, 58]]), metal, OUTLINE, 7);
    paint(smooth(c, [[-34, 24], [-26, 50], [-8, 62]], false), null, light, 6);
    paint(smooth(c, [[-42, 12], [-24, -18], [0, -28], [24, -18], [42, 12]]), metal, OUTLINE, 6);
    paint(roundRect(c, 0, 13, 100, 13, 6), light, OUTLINE, 5);
    paint(roundRect(c, 0, 80, 40, 11, 5), metal, OUTLINE, 5);
}

function drawLindenCenser(c) {
    censer(c, WOOD, WOOD_LIGHT);
    paint(circle(c, -14, -6, 5), OUTLINE, null);
    paint(circle(c, 14, -6, 5), OUTLINE, null);
}

function drawHerbCenser(c) {
    censer(c, "#4E7A4A", "#A6E08C");
    paint(smooth(c, [[0, 60], [-18, 44], [0, 24], [18, 44]]), "#CFE8A0", OUTLINE, 4);
    paint(circle(c, -58, -30, 11), "#A6E08C", OUTLINE, 4, 80);
    paint(circle(c, 58, -44, 9), "#A6E08C", OUTLINE, 4, 80);
}

function drawAmberRosary(c) {
    for (var i = 0; i < 12; i++) {
        var a = (i * 30 + 15) * Math.PI / 180;
        var x = Math.sin(a) * 58, y = -22 - Math.cos(a) * 54;
        paint(circle(c, x, y, 14), AMBER, OUTLINE, 5);
        paint(circle(c, x - 4, y - 4, 4), "#FFE9A0", null);
    }
    line(c, [[0, 36], [0, 50]], GOLD, 5);
    paint(smooth(c, [[0, 44], [16, 66], [0, 88], [-16, 66]]), "#D9731E", OUTLINE, 5);
    paint(circle(c, -4, 62, 4), "#FFE9A0", null);
}

function drawDeadWaterPhial(c) {
    line(c, [[-46, -88], [-26, -62], [0, -50], [26, -62], [46, -88]], STEEL, 5, true);
    paint(roundRect(c, 0, -40, 30, 26, 6), "#9FB3B0", OUTLINE, 5);
    paint(roundRect(c, 0, -54, 40, 14, 5), STEEL, OUTLINE, 5);
    paint(smooth(c, [[-16, -30], [16, -30], [46, 22], [40, 66], [0, 84], [-40, 66], [-46, 22]]), "#7C9AA6", OUTLINE, 7);
    paint(smooth(c, [[-38, 18], [0, 10], [38, 18], [34, 60], [0, 76], [-34, 60]]), "#2E4A5A", null);
    paint(smooth(c, [[0, 18], [13, 42], [0, 58], [-13, 42]]), "#BFE0EA", OUTLINE, 4);
    paint(smooth(c, [[-34, 40], [-30, 14], [-16, -10]], false), null, "#FFFFFF", 5, 70);
}

// ---------- artifacts ----------

function cord(c, color) { line(c, [[-52, -88], [-34, -50], [0, -30], [34, -50], [52, -88]], color, 6, true); }

function drawClayAmulet(c) {
    cord(c, LEATHER);
    paint(circle(c, 0, 26, 54), "#B0704A", OUTLINE, 7);
    paint(smooth(c, [[4, 26], [-8, 18], [-18, 32], [0, 46], [24, 34], [20, 4], [-14, -6], [-36, 20], [-26, 54]], false), null, "#E0A67C", 7);
    paint(circle(c, 0, -16, 6), OUTLINE, null);
}

function drawLinenCharm(c) {
    cord(c, "#B0402F");
    paint(smooth(c, [[-16, -20], [16, -20], [48, 26], [42, 70], [0, 84], [-42, 70], [-48, 26]]), "#E6DCC0", OUTLINE, 7);
    paint(smooth(c, [[-30, -42], [0, -32], [30, -42], [16, -18], [-16, -18]]), "#F5EEDC", OUTLINE, 6);
    line(c, [[-18, -18], [18, -18]], "#B0402F", 7);
    for (var i = -1; i <= 1; i++) paint(diamond(c, i * 24, 38, 9), "#B0402F", null);
}

function drawWolfPeltCloak(c) {
    paint(smooth(c, [[-30, -52], [30, -52], [62, 20], [74, 82], [34, 72], [0, 88], [-34, 72], [-74, 82], [-62, 20]]), "#6E6A70", OUTLINE, 7);
    paint(smooth(c, [[0, -40], [14, 20], [10, 76], [-10, 76], [-14, 20]]), "#3A3640", null);
    paint(smooth(c, [[-56, -38], [-38, -72], [0, -84], [38, -72], [56, -38], [34, -26], [18, -36], [0, -22], [-18, -36], [-34, -26]]), "#C9C2B6", OUTLINE, 6);
    paint(circle(c, 0, -28, 11), GOLD, OUTLINE, 5);
}

function drawStrawDoll(c) {
    line(c, [[-64, -8], [64, -8]], "#E2CF8C", 18);
    paint(smooth(c, [[-20, -22], [20, -22], [26, 24], [48, 84], [0, 78], [-48, 84], [-26, 24]]), "#E2CF8C", OUTLINE, 7);
    paint(circle(c, 0, -52, 28), "#E2CF8C", OUTLINE, 7);
    for (var i = -2; i <= 2; i++) paint(shape(c, [[i * 7, 30], [i * 16, 72]], false), null, "#A68A4A", 4);
    line(c, [[-22, 20], [22, 20]], "#B0402F", 9);
    line(c, [[-16, -24], [16, -24]], "#B0402F", 7);
    line(c, [[-52, -8], [-48, -8]], "#B0402F", 12);
    line(c, [[48, -8], [52, -8]], "#B0402F", 12);
}

function drawAmberNecklace(c) {
    line(c, [[-70, -80], [-58, -14], [0, 24], [58, -14], [70, -80]], LEATHER, 6, true);
    var drops = [[-56, -4, 13], [-30, 20, 16], [30, 20, 16], [56, -4, 13], [0, 40, 24]];
    for (var i = 0; i < drops.length; i++) {
        var d = drops[i];
        paint(smooth(c, [[d[0], d[1] - d[2] * 1.2], [d[0] + d[2], d[1] + d[2] * 0.4], [d[0], d[1] + d[2] * 1.3], [d[0] - d[2], d[1] + d[2] * 0.4]]), AMBER, OUTLINE, 5);
        paint(circle(c, d[0] - d[2] * 0.3, d[1], d[2] * 0.25), "#FFF1B0", null);
    }
}

function drawRosettePendant(c) {
    cord(c, LEATHER);
    paint(circle(c, 0, 26, 56), WOOD, OUTLINE, 7);
    paint(circle(c, 0, 26, 46), WOOD_LIGHT, null);
    for (var i = 0; i < 6; i++) {
        var a = i * 60 * Math.PI / 180, s = Math.sin(a), k = Math.cos(a);
        paint(smooth(c, [[0, 26], [s * 22 + k * 9, 26 - k * 22 + s * 9], [s * 42, 26 - k * 42], [s * 22 - k * 9, 26 - k * 22 - s * 9]]), "#F2DFB8", OUTLINE, 3);
    }
    paint(circle(c, 0, 26, 6), GOLD, OUTLINE, 3);
}

function drawSerpentRing(c) {
    glow(c, 0, 18, 78, "#5FB04A");
    paint(circle(c, 0, 26, 48), null, OUTLINE, 32);
    paint(circle(c, 0, 26, 48), null, "#4E9A4A", 22);
    paint(circle(c, 0, 26, 52), null, "#A6E08C", 4);
    paint(smooth(c, [[-32, -22], [-18, -46], [12, -50], [36, -32], [20, -14], [-12, -8]]), "#4E9A4A", OUTLINE, 6);
    paint(circle(c, 12, -32, 5), "#FFE14A", OUTLINE, 3);
    paint(shape(c, [[-16, -46], [-20, -72], [-6, -60], [2, -80], [10, -60], [24, -70], [18, -48]]), GOLD, OUTLINE, 5);
}

function drawKupalaWreath(c) {
    glow(c, 0, 0, 86, "#A8E4F0");
    for (var i = 0; i < 16; i++) {
        var a = i * 22.5 * Math.PI / 180;
        var l = paint(oval(c, Math.sin(a) * 56, -Math.cos(a) * 56, 13, 24), i % 2 ? "#5C8A3E" : "#86B85A", OUTLINE, 4);
        l.rotate(-(i * 22.5 + 70));
    }
    var colors = ["#7C9BE6", "#F2D26A", "#E8705C", "#F5EEDC", "#7C9BE6", "#F2D26A"];
    for (var f = 0; f < 6; f++) {
        var b = f * 60 * Math.PI / 180;
        paint(star(c, Math.sin(b) * 56, -Math.cos(b) * 56, 18, 9, 6), colors[f], OUTLINE, 4);
        paint(circle(c, Math.sin(b) * 56, -Math.cos(b) * 56, 5), "#FFFFFF", null);
    }
}
