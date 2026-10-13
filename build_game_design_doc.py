from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.enum.section import WD_SECTION

OUT = r"D:\UnityProject\Breakout\手机游戏当前版本设计说明.docx"

def shade(cell, fill):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = tcPr.find(qn('w:shd'))
    if shd is None:
        shd = OxmlElement('w:shd')
        tcPr.append(shd)
    shd.set(qn('w:fill'), fill)

def borders(table, color='D9D9D9'):
    tbl = table._tbl
    tblPr = tbl.tblPr
    b = tblPr.first_child_found_in('w:tblBorders')
    if b is None:
        b = OxmlElement('w:tblBorders')
        tblPr.append(b)
    for edge in ('top','left','bottom','right','insideH','insideV'):
        tag = 'w:' + edge
        el = b.find(qn(tag))
        if el is None:
            el = OxmlElement(tag)
            b.append(el)
        el.set(qn('w:val'), 'single')
        el.set(qn('w:sz'), '4')
        el.set(qn('w:space'), '0')
        el.set(qn('w:color'), color)

def set_cell_text(cell, text, bold=False, color='000000', size=9.5):
    cell.text = ''
    p = cell.paragraphs[0]
    p.paragraph_format.space_after = Pt(2)
    r = p.add_run(str(text))
    r.bold = bold
    r.font.name = 'Microsoft YaHei'
    r._element.rPr.rFonts.set(qn('w:eastAsia'), 'Microsoft YaHei')
    r.font.size = Pt(size)
    r.font.color.rgb = RGBColor.from_string(color)
    cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER

def table(doc, headers, rows, widths=None):
    t = doc.add_table(rows=1, cols=len(headers))
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    t.style = 'Table Grid'
    borders(t)
    for i, h in enumerate(headers):
        set_cell_text(t.rows[0].cells[i], h, True, 'FFFFFF', 9.5)
        shade(t.rows[0].cells[i], '244A66')
    for ri, row in enumerate(rows):
        cells = t.add_row().cells
        for i, value in enumerate(row):
            set_cell_text(cells[i], value)
            if ri % 2 == 1:
                shade(cells[i], 'F2F6F8')
    if widths:
        for row in t.rows:
            for i, width in enumerate(widths):
                row.cells[i].width = Inches(width)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)
    return t

def heading(doc, text, level=1):
    p = doc.add_paragraph(style=f'Heading {level}')
    p.paragraph_format.space_before = Pt(12 if level == 1 else 7)
    p.paragraph_format.space_after = Pt(5)
    r = p.add_run(text)
    r.font.name = 'Microsoft YaHei'
    r._element.rPr.rFonts.set(qn('w:eastAsia'), 'Microsoft YaHei')
    r.font.color.rgb = RGBColor(0,0,0)
    return p

def para(doc, text, bold_prefix=None):
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(5)
    p.paragraph_format.line_spacing = 1.15
    if bold_prefix and text.startswith(bold_prefix):
        r = p.add_run(bold_prefix)
        r.bold = True
        r.font.name = 'Microsoft YaHei'
        r._element.rPr.rFonts.set(qn('w:eastAsia'), 'Microsoft YaHei')
        r.font.size = Pt(10.5)
        rest = text[len(bold_prefix):]
        r2 = p.add_run(rest)
        r2.font.name = 'Microsoft YaHei'
        r2._element.rPr.rFonts.set(qn('w:eastAsia'), 'Microsoft YaHei')
        r2.font.size = Pt(10.5)
    else:
        r = p.add_run(text)
        r.font.name = 'Microsoft YaHei'
        r._element.rPr.rFonts.set(qn('w:eastAsia'), 'Microsoft YaHei')
        r.font.size = Pt(10.5)
    return p

doc = Document()
sec = doc.sections[0]
sec.top_margin = Inches(0.65)
sec.bottom_margin = Inches(0.65)
sec.left_margin = Inches(0.75)
sec.right_margin = Inches(0.75)

styles = doc.styles
styles['Normal'].font.name = 'Microsoft YaHei'
styles['Normal']._element.rPr.rFonts.set(qn('w:eastAsia'), 'Microsoft YaHei')
styles['Normal'].font.size = Pt(10.5)
for name, size in [('Title', 24), ('Heading 1', 15), ('Heading 2', 12)]:
    styles[name].font.name = 'Microsoft YaHei'
    styles[name]._element.rPr.rFonts.set(qn('w:eastAsia'), 'Microsoft YaHei')
    styles[name].font.size = Pt(size)
    styles[name].font.bold = True
    styles[name].font.color.rgb = RGBColor(0,0,0)

p = doc.add_paragraph(style='Title')
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
r = p.add_run('手机反弹鸡蛋游戏当前版本设计说明')
r.font.name = 'Microsoft YaHei'
r._element.rPr.rFonts.set(qn('w:eastAsia'), 'Microsoft YaHei')
r.font.color.rgb = RGBColor(0,0,0)

p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
r = p.add_run('玩家角色：母鸡　敌人角色：狐狸　当前工程：Breakout')
r.font.name = 'Microsoft YaHei'; r._element.rPr.rFonts.set(qn('w:eastAsia'), 'Microsoft YaHei'); r.font.size = Pt(11); r.font.color.rgb = RGBColor(90,90,90)

para(doc, '这份文档汇总当前 Unity 关卡已经实现的玩法、对象、回合流程、神器效果、敌人行为和主要可调参数，方便后续继续制作、测试和调整。')

heading(doc, '一 游戏核心玩法')
para(doc, '游戏采用手机竖屏的打砖块和弹球玩法。玩家位于地图底部，按住屏幕或鼠标进行瞄准，松开后依次发射鸡蛋。鸡蛋会与墙壁、狐狸和其他障碍发生反弹。所有鸡蛋回收到玩家位置后，本回合结束，狐狸向下移动并补充新的狐狸。')
table(doc, ['项目', '当前设计'], [
    ['屏幕方向', '手机竖屏，目标比例 9:16'],
    ['棋盘网格', '7 列 × 10 行'],
    ['角色命名', '玩家称为母鸡；子弹统一称为鸡蛋；敌人统一称为狐狸'],
    ['发射方式', '按住屏幕或鼠标瞄准，松开后发射'],
    ['回合结束条件', '所有鸡蛋都回收到玩家位置；紫色射击狐狸的子弹也必须全部结束'],
    ['失败条件', '生命值降到 0'],
])

heading(doc, '二 一回合的完整流程')
for text in [
    '1. 玩家在底部选择发射方向，系统显示带有反弹效果的轨迹预览。',
    '2. 松开输入后，鸡蛋按照列表顺序一颗一颗发射，默认每回合 3 颗。',
    '3. 鸡蛋碰到墙壁或狐狸时使用方形碰撞逻辑反弹，并对目标造成伤害。不同鸡蛋拥有自己的效果。',
    '4. 鸡蛋全部回收后，先结算烧伤、经验和死亡动画，再处理狐狸移动。',
    '5. 狐狸移动完成后，清理死亡狐狸尸体，检查空位并生成新的狐狸。',
    '6. 每 3 回合在地图上半部分的空格生成一个宝箱；每回合结束还会检查紫色狐狸的射击。',
    '7. 如果鸡蛋长时间没有回收，系统会周期性提高场上鸡蛋速度，避免回合卡住。',
]:
    para(doc, text)

heading(doc, '三 玩家和生命系统')
table(doc, ['参数', '当前值', '说明'], [
    ['初始生命', '5', '当前场景已修正为 5'],
    ['最大生命', '5', '升级时恢复 1 点，但不超过最大生命'],
    ['玩家 Y 坐标', '-8.5', '当前场景值'],
    ['玩家移动动画', '0.2 秒', '回合结束后移动到第一颗鸡蛋回收位置'],
    ['生命损失', '狐狸到达底部或紫色狐狸子弹命中', '生命降为 0 后游戏结束'],
])
para(doc, '玩家每次升级恢复 1 点生命。升级不再自动增加普通鸡蛋；额外鸡蛋主要来自神器或测试获取。')

heading(doc, '四 鸡蛋系统')
table(doc, ['参数', '当前值', '说明'], [
    ['基础鸡蛋数量', '3', '每回合默认发射数量，可在 Inspector 修改'],
    ['鸡蛋速度', '13', '当前场景值'],
    ['鸡蛋半径', '0.16', '实际直径约 0.32'],
    ['连续发射间隔', '0.12 秒', '鸡蛋不会同时生成，避免彼此碰撞'],
    ['长时间未回收时间', '4 秒', '超过后开始自动加速'],
    ['每次加速倍率', '2 倍', '当前场景值'],
    ['加速间隔', '2 秒', '每隔该时间再次加速'],
])
para(doc, '鸡蛋之间会忽略碰撞，因此同一批鸡蛋会尽量保持相同的发射轨迹。玩家本身不会被自己的鸡蛋反弹。鸡蛋使用方形碰撞体，轨迹预览也会计算鸡蛋宽度。')

heading(doc, '五 鸡蛋发射顺序')
para(doc, '玩家拥有的特殊鸡蛋保存在一个列表中。每次获得新的神器鸡蛋时，新鸡蛋插入列表最前面，因此最新获得的鸡蛋会在下一回合最先发射。特殊鸡蛋发射完后，再发射普通鸡蛋。特殊鸡蛋跨回合永久保留，不会因为使用一回合而消失。')

heading(doc, '六 瞄准和轨迹预览')
table(doc, ['参数', '当前值', '说明'], [
    ['轨迹预览长度', '16', '轨迹显示的最大长度'],
    ['预览反弹次数', '2', '预览最多计算两次反射'],
    ['最低瞄准 Y', '-7', '目标低于该坐标时禁止发射'],
    ['安全线', '使用最低瞄准 Y', '红色安全线位置会跟随该坐标变化'],
])
para(doc, '红色安全线是场景中的独立对象，可在编辑模式调整图片、颜色、长度、宽度和 Sprite 的 Tiled 或 Sliced 设置。外围墙体的碰撞保留，但 SpriteRenderer 隐藏。')

heading(doc, '七 网格和狐狸生成')
table(doc, ['参数', '当前值', '说明'], [
    ['列数', '7', '横向 7 格'],
    ['行数', '10', '纵向 10 格'],
    ['初始狐狸数量', '3 到 4', '在上半部分空位随机生成'],
    ['场上狐狸上限', '8', '每升一级增加 1'],
    ['每回合补充数量', '2', '每升一级额外增加 1'],
    ['初始生成顶部行数', '3', '只在最上方区域生成'],
    ['生成范围扩展', '每 3 回合向下扩展 1 排'],
    ['最大生成范围', '5 排', '绝不会超过 5 排'],
    ['底部保留行数', '3', '底部区域不生成狐狸'],
    ['狐狸生命', '50', '普通狐狸默认值'],
    ['每次鸡蛋命中伤害', '10', '普通狐狸和特殊狐狸默认使用该伤害'],
    ['狐狸碰撞扩展', '0.06', '碰撞箱比格子略大，减少从缝隙穿过'],
])
para(doc, '狐狸和宝箱只会生成在没有其他狐狸、宝箱占用的格子里。所有狐狸移动完成后才会生成新的狐狸，以避免新旧对象在同一格重叠。')

heading(doc, '八 狐狸类型')
table(doc, ['类型', '外观', '生命和上限', '特殊行为'], [
    ['普通狐狸', '粉红色', '50；受总狐狸上限限制', '每回合向下移动 1 格'],
    ['紫色射击狐狸', '紫色', '30；最多 3 只', '和普通狐狸一样移动；只在地图下半部分向母鸡发射子弹；所有紫色狐狸子弹结束后才能进入下一回合'],
    ['绿色冲刺狐狸', '绿色', '普通狐狸生命；最多 2 只', '尝试向下移动；如果路径被占用会继续寻找落点；最终落点超出网格则停留原地；跳过宝箱时有放大缩小的跳跃效果'],
    ['深蓝高血量狐狸', '深蓝色', '150；最多 2 只', '主要特点是生命值高，其他移动和占格规则与普通狐狸一致'],
])
table(doc, ['紫色狐狸参数', '当前值'], [['初始数量', '1'], ['数量上限', '3'], ['子弹伤害', '0.25 HP'], ['子弹速度', '18']])

heading(doc, '九 狐狸移动和动画')
para(doc, '狐狸不会直接瞬移，而是按照敌人移动时间向目标格移动。移动到宝箱所在格时会跳过宝箱，表现为先放大、跳起，再缩小落地。宝箱不会移动。狐狸生成时会从小变大；狐狸死亡时会先隐藏血条、取消碰撞、变暗并压扁到约一半高度，同时向下偏移，然后在回合结束前后缩小清除。被烧死的狐狸会在烧伤结算后直接播放缩小消失效果。')

heading(doc, '十 宝箱和神器选择')
table(doc, ['项目', '当前设计'], [
    ['生成间隔', '每 3 回合生成 1 个'],
    ['生成区域', '地图上半部分的空格'],
    ['生命值', '50'],
    ['每次命中伤害', '10'],
    ['血条颜色', '绿色'],
    ['移动规则', '不移动；狐狸遇到宝箱会跳过去'],
    ['打开宝箱', '暂停游戏，弹出 3 个神器供玩家三选一'],
])
para(doc, '当前还保留了一个测试用的神器获取窗口，可以直接弹出神器列表，点击任意神器获取，并通过退出按钮关闭窗口。')

heading(doc, '十一 当前神器')
table(doc, ['神器', '获得内容', '效果'], [
    ['火焰煎蛋', '额外获得 1 个火焰煎蛋', '命中狐狸后点燃它。被点燃的狐狸颜色变暗，身后显示更大的火焰贴图；回合结束结算一次相当于 100% 基础伤害的烧伤，然后恢复正常颜色并移除火焰效果。不再向附近狐狸扩散。'],
    ['雪球鸡蛋', '额外获得 1 个雪球鸡蛋', '每次反弹增加 10% 伤害，包含墙壁反弹和狐狸身上反弹；达到 180% 伤害时碎裂，本回合消失。碎裂时原地分裂出 4 个较大的小雪球碎片。雪球伤害增加时体积和方形碰撞体同步变大。'],
])

heading(doc, '十二 经验和升级')
table(doc, ['参数', '当前值'], [
    ['初始等级', '1'],
    ['基础升级经验', '100'],
    ['经验曲线关键点', '1 级 100；2 级 140；4 级 230；7 级 400；10 级 650'],
    ['每只狐狸经验', '10'],
    ['经验掉落位置', '狐狸脚下'],
    ['吸收时间', '所有狐狸行动、射击和投掷等操作结束后，经验才吸到母鸡脚下'],
    ['升级奖励', '恢复 1 HP；不再自动增加普通鸡蛋'],
])
para(doc, '经验条显示在右上角，等级和生命值显示在顶部。另有一个测试按钮，可以直接让玩家升级。')

heading(doc, '十三 UI 和场景表现')
para(doc, '当前 UI 字体已经整体放大，便于手机屏幕阅读。顶部显示生命、等级和经验条；游戏结束时显示较大的结束文字。网格背景使用深灰色和浅灰色交替格子。红色安全线保留用于提示最低发射区域。')

heading(doc, '十四 编辑模式素材库')
para(doc, '场景中有一个 Visual Asset Library 对象，展开后可以在不运行游戏的情况下调整素材。运行时生成的对象会读取素材库中的 Sprite、颜色和缩放。当前素材包括玩家、普通鸡蛋、火焰煎蛋、雪球鸡蛋、经验球、敌人子弹、四种狐狸、宝箱、深浅网格、火焰、雪球碎片以及血条。')
para(doc, '素材库中的样例已经按当前游戏实际尺寸初始化。调整样例的 Scale 后，对应的游戏对象图片长宽会同步改变；雪球后续增长也会以调整后的雪球尺寸为基础。')

heading(doc, '十五 当前主要脚本')
table(doc, ['文件', '作用'], [
    ['Assets/Scripts/MobileBounceGame.cs', '主游戏流程、回合、发射、轨迹、网格、生成、敌人、宝箱、经验、升级和 UI'],
    ['Assets/Scripts/MobileBounceVisualLibrary.cs', '编辑模式素材库，保存可调整的图片、颜色和尺寸样例'],
    ['Assets/Scenes/SampleScene.unity', '当前游戏场景、对象引用和 Inspector 参数'],
])

heading(doc, '十六 当前已知可继续调整的方向')
for text in [
    '更换素材库中的正式角色图片和鸡蛋图片。',
    '继续调整不同狐狸的颜色、动画速度和血条位置。',
    '把神器选择窗口进一步制作成正式的手机 UI。',
    '加入声音、粒子、受击闪白、火焰燃烧动画和雪球碎裂音效。',
    '根据实际手机测试结果调整碰撞扩展、鸡蛋速度和敌人生成难度。',
]:
    para(doc, '• ' + text)

doc.save(OUT)
print(OUT)
