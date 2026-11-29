"""生成 WindowTV 的物品图标：32x32 像素风复古电视（原创）。

为什么是 32x32：游戏里 1 格 = 16 贴图像素，物品占格和绘制尺寸都由贴图尺寸算出来
（GameItem.SetSpriteAndShapeFromMod 用 sprite.rect / UISettings.gridSize）。
48x48 的图就是 3x3 那么大，光改 GridShape 只会让画面溢出到旁边的格子上。
32x32 = 2x2，和名片打印机一致。

用整数坐标逐块绘制，保证像素边缘干净。
"""

import os
import sys

from PIL import Image, ImageDraw

SIZE = 32

# ---- 调色板（整体压暗，和游戏里偏暗的货架氛围更协调）----
INK = (37, 25, 15, 255)        # 最外层描边，深棕而不是纯黑
SHADE = (64, 45, 28, 255)      # 阴影/脚
SHELL = (192, 170, 130, 255)   # 机身主色（米黄木壳）
SHELL_HI = (209, 195, 164, 255)  # 顶部高光
SHELL_LO = (164, 140, 94, 255)  # 底部与右侧暗部
PANEL = (70, 52, 36, 255)      # 右侧控制面板：深棕，和浅机身拉开对比
KNOB = (194, 173, 133, 255)    # 旋钮：米色，深底更亮
BEZEL = (24, 25, 33, 255)      # 屏幕外框
GLASS_LO = (16, 25, 36, 255)   # 屏幕底色

BARS = [
    (177, 64, 56, 255),    # 红
    (191, 114, 47, 255),   # 橙
    (198, 166, 62, 255),   # 黄
    (91, 149, 77, 255),    # 绿
    (64, 150, 144, 255),   # 青
    (60, 98, 152, 255),    # 蓝
    (113, 81, 144, 255),   # 紫
]


def px(d, x, y, color):
    d.point((x, y), fill=color)


def rect(d, x0, y0, x1, y1, color):
    """含端点填充。"""
    d.rectangle([x0, y0, x1, y1], fill=color)


def box(d, x0, y0, x1, y1, color):
    """1px 边框。"""
    d.rectangle([x0, y0, x1, y1], outline=color)


def build():
    img = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    # ---------- 兔耳天线（先画，压在机身后面）----------
    # 45 度斜线：每行左移 1px、每条 2px 宽；末端多画两级，插进小球里不留缝
    for i in range(7):
        y = 9 - i
        left = 11 - i
        right = 20 + i
        rect(d, left, y, left + 1, y, INK)
        rect(d, right, y, right + 1, y, INK)
    # 顶端实心小球 + 高光（后画，压住斜线末端）
    rect(d, 3, 2, 5, 4, INK)
    rect(d, 26, 2, 28, 4, INK)
    px(d, 4, 3, SHELL_HI)
    px(d, 27, 3, SHELL_HI)

    # ---------- 机身 ----------
    rect(d, 1, 9, 30, 26, INK)           # 描边底
    rect(d, 2, 10, 29, 25, SHELL)        # 面板
    rect(d, 2, 10, 29, 11, SHELL_HI)     # 顶部高光
    rect(d, 28, 12, 29, 23, SHELL_LO)    # 右侧暗边
    rect(d, 2, 23, 29, 25, SHELL_LO)     # 底部暗部
    box(d, 1, 9, 30, 26, INK)            # 再压一次描边，防止填充盖住

    # ---------- 屏幕 ----------
    rect(d, 4, 13, 21, 23, BEZEL)
    rect(d, 5, 14, 20, 14, (10, 11, 16, 255))   # 屏幕上沿内阴影，做出凹陷感
    rect(d, 6, 15, 19, 21, GLASS_LO)

    # 彩条测试卡：7 条竖带，每条 2px
    x = 6
    for color in BARS:
        rect(d, x, 15, x + 1, 18, color)
        x += 2
    # 彩条下方的深色字幕区 + 扫描点
    rect(d, 6, 19, 19, 21, (30, 42, 56, 255))
    rect(d, 6, 20, 19, 20, (58, 84, 106, 255))
    px(d, 8, 21, (120, 150, 170, 255))
    px(d, 13, 21, (120, 150, 170, 255))
    px(d, 18, 21, (120, 150, 170, 255))

    # ---------- 右侧控制面板 ----------
    rect(d, 22, 13, 27, 22, PANEL)
    box(d, 22, 13, 27, 22, SHELL_LO)
    # 两个旋钮：3x3 实心，右下角一颗暗像素做圆角，别去四角（会变成十字）
    for ky in (14, 18):
        rect(d, 23, ky, 25, ky + 2, KNOB)
        px(d, 25, ky + 2, SHELL_LO)
        px(d, 23, ky, (238, 226, 200, 255))
    # 扬声器格栅
    rect(d, 23, 21, 26, 21, KNOB)

    # ---------- 底座与脚 ----------
    rect(d, 11, 26, 20, 26, SHELL_LO)
    rect(d, 5, 27, 8, 29, INK)
    rect(d, 23, 27, 26, 29, INK)
    rect(d, 6, 27, 7, 28, SHADE)
    rect(d, 24, 27, 25, 28, SHADE)

    return img


def main():
    out_dir = os.path.dirname(os.path.abspath(__file__))
    root = os.path.dirname(out_dir)
    img = build()

    icon_path = os.path.join(out_dir, "television.png")
    img.save(icon_path)

    # 游戏读的那份
    game_path = os.path.join(root, "Textures", "Items", "television.png")
    img.save(game_path)

    # 8 倍放大预览，方便肉眼检查像素
    img.resize((SIZE * 8, SIZE * 8), Image.NEAREST).save(os.path.join(out_dir, "preview_x8.png"))
    print("saved", icon_path)
    print("saved", game_path)


if __name__ == "__main__":
    sys.exit(main())
