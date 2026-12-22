from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.enum.section import WD_SECTION

OUT = 'QA_GD01_A3_NinelifeCat.docx'

def shade(cell, fill):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement('w:shd')
    shd.set(qn('w:fill'), fill)
    tcPr.append(shd)

def set_cell_text(cell, text, bold=False, color=None, size=10):
    cell.text = ''
    p = cell.paragraphs[0]
    p.paragraph_format.space_after = Pt(0)
    r = p.add_run(text)
    r.bold = bold
    r.font.name = 'Times New Roman'
    r._element.rPr.rFonts.set(qn('w:eastAsia'), 'Microsoft YaHei')
    r.font.size = Pt(size)
    if color:
        r.font.color.rgb = RGBColor(*color)
    cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.TOP

def add_case(doc, title, precondition, expected, rows):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(8)
    r = p.add_run('Test Title: '); r.bold = True; r.italic = True
    r = p.add_run(title); r.bold = True
    p = doc.add_paragraph()
    r = p.add_run('Precondition: '); r.bold = True; r.italic = True
    p.add_run(precondition)
    p = doc.add_paragraph()
    r = p.add_run('Expected Behavior: '); r.bold = True; r.italic = True
    p.add_run(expected)
    table = doc.add_table(rows=1, cols=3)
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.style = 'Table Grid'
    widths = [Inches(.55), Inches(2.25), Inches(4.55)]
    for i, h in enumerate(['Step', 'Input', 'Expected Outcome']):
        cell = table.rows[0].cells[i]
        cell.width = widths[i]
        shade(cell, '0B7285')
        set_cell_text(cell, h, bold=True, color=(255,255,255), size=10)
    for step, inp, out in rows:
        cells = table.add_row().cells
        for i, val in enumerate([str(step), inp, out]):
            cells[i].width = widths[i]
            set_cell_text(cells[i], val, size=9)
    doc.add_paragraph()

doc = Document()
sec = doc.sections[0]
sec.top_margin = Inches(.65); sec.bottom_margin = Inches(.65)
sec.left_margin = Inches(.7); sec.right_margin = Inches(.7)
styles = doc.styles
for name in ['Normal', 'Title', 'Heading 1', 'Heading 2']:
    styles[name].font.name = 'Times New Roman'
    styles[name]._element.rPr.rFonts.set(qn('w:eastAsia'), 'Microsoft YaHei')
styles['Normal'].font.size = Pt(10)

p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
r = p.add_run('HW Assignment #3\n')
r.bold = True; r.font.size = Pt(18); r.font.name = 'Times New Roman'
r = p.add_run('NinelifeCat – QA Test Cases')
r.bold = True; r.font.size = Pt(15)
p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.add_run('Student: ____________________    Class: GD01    Date: 2026-12-14')

doc.add_heading('Feature 1: Damage System 伤害系统', level=1)
doc.add_paragraph('Scope: damage calculation, repeated hits, invincibility frames, and damage reduction. The cases use the project concepts of Health, Defense, Dodge Chance, melee enemies, hit feedback, and the combat HUD.')

add_case(doc, 'Damage Calculation and Defense Reduction',
         'Using player character A with a visible health bar and a melee enemy whose attack damage is known. Player Defense is set to a known value, for example 2.',
         'The final health loss equals the incoming damage after Defense reduction, never becomes negative, and the HUD updates to the new Health value.',
         [(1,'Start a combat encounter and record current Health, Max Health, and Defense.','Player character A and a melee enemy are active; the HUD shows Health/Max Health.'),
          (2,'Allow the enemy attack to connect once.','A hit feedback effect and damage response play on the player.'),
          (3,'Compare Health before and after the hit.','Health decreases by the calculated post-Defense amount; damage is not greater than the incoming attack and is not below zero.'),
          (4,'Repeat with a different known enemy attack value.','The result changes consistently with the attack value and the same Defense rule.'),
          (5,'Observe the health bar and health text.','The fill and numeric Health/Max Health display match the calculated remaining Health.')])

add_case(doc, 'Repeated Damage and Invincibility Frames',
         'Player character A is in melee range of an enemy that can make two attacks in quick succession. The attack animation or hit event can be observed.',
         'One attack deals damage once; additional hit events during the invincibility window do not deal repeated damage. A later attack after the window can damage the player again.',
         [(1,'Stand in range and wait for the enemy attack to begin.','The enemy approaches and plays its attack animation.'),
          (2,'Let the attack connect and immediately keep the player inside the hit area.','One damage event occurs and hit feedback is shown.'),
          (3,'Observe the next frames of the same attack or overlapping hitbox.','Health does not continue to drop every frame; no duplicate damage is applied during invincibility frames.'),
          (4,'Wait until the invincibility period has ended.','The player returns to the normal vulnerable state.'),
          (5,'Allow a separate enemy attack to connect.','The later attack deals damage once and the HUD updates again.')])

add_case(doc, 'Dodge and Damage Reduction Edge Cases',
         'Player character A has a non-zero Dodge Chance and Defense. Use repeated attempts or a controlled test configuration so both a dodge and a successful hit can be observed.',
         'A successful dodge prevents Health loss; a non-dodged hit applies Defense reduction. Defense cannot create negative damage.',
         [(1,'Trigger the same enemy attack several times.','At least one attempt can resolve as a dodge and another as a successful hit.'),
          (2,'Observe a dodged attack.','Health is unchanged and the game presents the dodge/avoid result without a damage reduction calculation being applied.'),
          (3,'Observe a successful hit with Defense higher than incoming damage.','Health remains unchanged or loses zero damage; Health never increases and never becomes negative.'),
          (4,'Observe a successful hit with incoming damage greater than Defense.','Health decreases by incoming damage minus Defense, with the result clamped at zero if necessary.')])

doc.add_heading('Feature 2: Weapon Durability 武器耐久系统', level=1)
doc.add_paragraph('Scope: durability/energy consumption, recovery, reaching zero, and reuse after recovery. In the current project UI this resource is presented as weapon energy/wear; the cases therefore treat the visible weapon resource as the durability value.')

add_case(doc, 'Weapon Durability Consumption',
         'Player character A has a selected weapon with a visible weapon slot and a non-zero durability/energy value. Use a weapon with a known cost, such as the Companion weapon or All In ability.',
         'Each valid weapon use consumes the configured durability/energy cost exactly once, and the selected weapon slot displays the reduced value.',
         [(1,'Equip/select the weapon and record its current durability/energy.','The weapon is highlighted in the HUD and its current value is visible.'),
          (2,'Perform one valid attack or ability use.','The attack executes and the durability/energy decreases by the configured cost.'),
          (3,'Perform a second valid use after the first action completes.','The second action executes and consumes one additional cost; no extra consumption occurs from a single input.'),
          (4,'Hover over the weapon slot or inspect its tooltip.','The displayed value and description match the current remaining durability/energy.')])

add_case(doc, 'Durability Reaches Zero and Prevents Use',
         'A selected weapon has durability/energy equal to one cost unit or is configured so the next valid use reaches zero.',
         'The final permitted use reduces durability to zero. Further use is blocked or produces the intended empty-resource feedback, and the weapon does not execute an attack without durability.',
         [(1,'Use the weapon until its displayed durability/energy reaches zero.','The last permitted attack executes; the value reaches exactly zero and does not become negative.'),
          (2,'Press the same attack input again.','No weapon attack, projectile, damage event, or extra durability subtraction occurs.'),
          (3,'Observe the weapon slot and tooltip.','The weapon shows an empty/depleted state and communicates that it cannot currently be used.'),
          (4,'Switch to another available weapon if applicable.','Other weapons remain usable if they have sufficient durability/energy.')])

add_case(doc, 'Durability Recovery and Reuse',
         'A weapon has previously reached zero durability/energy. A valid recovery source or recovery interval is available in the current gameplay flow.',
         'Recovery increases durability up to its configured maximum, does not exceed the maximum, and allows the weapon to be used again once it has sufficient durability.',
         [(1,'Trigger the project’s durability/energy recovery method or wait through the recovery interval.','The weapon value increases from zero according to the configured recovery behavior.'),
          (2,'Continue recovery after the value reaches its maximum.','The value remains capped at the maximum and does not overflow.'),
          (3,'Use the recovered weapon once.','The weapon executes normally and consumes the expected durability/energy cost.'),
          (4,'Observe the HUD during and after recovery.','The weapon slot and tooltip update consistently; the weapon is no longer shown as depleted.')])

doc.add_heading('Traceability Notes', level=1)
doc.add_paragraph('The test cases are based on the current project structure: CasinoCharacterStats exposes Health, MaxHealth, Defense-based damage reduction, and Dodge Chance; CasinoHitFeedback provides visible hit feedback; CasinoCombatHud presents Health and weapon resource slots; CasinoWeaponMechanics contains weapon-specific costs and magazine/energy tuning such as Companion Energy Cost and All In Minimum Energy Cost. If the final build labels the resource as Durability instead of Energy, replace the UI term in the observed result without changing the test intent.')

doc.save(OUT)
print(OUT)
