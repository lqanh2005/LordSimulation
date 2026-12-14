# Sinh 16 ô đường isometric 1x1 theo bảng màu của đường.ai
import sys
from PIL import Image, ImageDraw
out = sys.argv[1]
SS = 4                      # supersample
W, H, HC = 256, 128, 32     # hình thoi 256x128, gờ cao 32px
N = 8                       # lưới uv 8x8 -> bề dày gờ = 1/8 ô
FLOOR = (186, 148, 130, 255)
TOP = (250, 212, 171, 255)
FACE_V = (138, 112, 77, 255)   # mặt nhìn xuống-phải (-v)
FACE_U = (117, 89, 77, 255)    # mặt nhìn xuống-trái (-u)
CW, CH = W, H + HC
CX, CY = W / 2, HC + H / 2
def P(u, v, z=0.0):
    return ((CX + (u - v) * W / 2) * SS, (CY - (u + v - 1) * H / 2 - z) * SS)
# bit: 1 = +u (x+1), 2 = +v (y+1), 4 = -u (x-1), 8 = -v (y-1)
def occ(mask):
    g = [[False] * N for _ in range(N)]
    for i in range(N):
        for j in range(N):
            side = ((i == N - 1 and not mask & 1) or (j == N - 1 and not mask & 2)
                    or (i == 0 and not mask & 4) or (j == 0 and not mask & 8))
            # Không dựng cột riêng ở góc: góc giữa hai cạnh đều nối sẽ thành cột trơ giữa đường
            # (cạnh có gờ đã tự phủ cả hai ô góc của nó)
            g[i][j] = side
    return g
def render(mask):
    im = Image.new("RGBA", (CW * SS, CH * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([P(0, 0), P(1, 0), P(1, 1), P(0, 1)], fill=FLOOR)
    g = occ(mask)
    h = HC
    cells = sorted(((i, j) for i in range(N) for j in range(N) if g[i][j]), key=lambda c: -(c[0] + c[1]))
    for i, j in cells:
        u0, u1, v0, v1 = i / N, (i + 1) / N, j / N, (j + 1) / N
        # mặt -u (tại u0): hiện nếu ô bên trái trống và không phải biên đã nối
        if not (i > 0 and g[i - 1][j]) and not (i == 0 and mask & 4):
            d.polygon([P(u0, v0), P(u0, v1), P(u0, v1, h), P(u0, v0, h)], fill=FACE_U)
        if not (j > 0 and g[i][j - 1]) and not (j == 0 and mask & 8):
            d.polygon([P(u0, v0), P(u1, v0), P(u1, v0, h), P(u0, v0, h)], fill=FACE_V)
    for i, j in cells:
        u0, u1, v0, v1 = i / N, (i + 1) / N, j / N, (j + 1) / N
        d.polygon([P(u0, v0, h), P(u1, v0, h), P(u1, v1, h), P(u0, v1, h)], fill=TOP)
    return im.resize((CW, CH), Image.LANCZOS)
sheet = Image.new("RGBA", (CW * 4, CH * 4), (60, 90, 50, 255))
for m in range(16):
    t = render(m)
    t.save(f"{out}/Road_{m:02d}.png")
    sheet.alpha_composite(t, ((m % 4) * CW, (m // 4) * CH))
sheet.save(f"{out}/_preview_sheet.png")
print("ok", CW, CH)
