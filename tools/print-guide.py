from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics as fm
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.colors import HexColor
from reportlab.lib.utils import simpleSplit
import sys
fm.registerFont(TTFont('N', 'Vera.ttf'))
fm.registerFont(TTFont('B', 'VeraBd.ttf'))
c=canvas.Canvas(sys.argv[1],pagesize=(612,792))
c.setTitle('PictureFrame Studio • A frame by voice')
ink='#16393E';teal='#12695B';gold='#FFD289'
def text(x,y,s,n=14,f='N',color=ink):
 c.setFont(f,n); c.setFillColor(HexColor(color)); c.drawString(x,y,s)
 assert fm.stringWidth(s,f,n)+x<594,s
def start(num,title,strap):
 c.setFillColor(HexColor(ink));c.rect(0,654,612,138,fill=1,stroke=0)
 text(42,752,'PICTUREFRAME  STUDIO     /     0.27                                     PRACTICE     0'+str(num),11,'B',gold)
 text(42,704,title,30,'B','#ffffff');text(42,674,strap,14,'N','#ffffff')
 text(42,28,'FICTIONAL JOBS ONLY      /      GUIDED PRACTICE',10,'B',teal)
 text(518,28,str(num)+' / 2',11,'B')
def block(y,title,s):
 text(42,y,title,17,'B',teal)
 for ln in simpleSplit(s,'N',14,518):
  y-=21;text(42,y,ln)
 return y
start(1,'A frame by voice','One design is enough for today. Allow about three minutes.')
block(615,'1    Open the practice window','In the extracted folder, run Start Walkthrough.sh. Follow Start Here.txt. Wait for “Walnut sky” to confirm the assistant found the guide. Leave the checkbox off for now.')
block(498,'2    Describe a frame','Say “Ready” and describe a frame as you would to a colleague. Here is one example you can change.')
c.setFillColor(HexColor('#E5F2EF'));c.roundRect(40,344,532,81,10,fill=1,stroke=0)
text(58,393,'“Give me an 18 by 12 inch opening, walnut,',17,'B')
text(58,365,'one ivory mat and UV glass.”',17,'B')
block(308,'3    Check the readback','Check the width, height and materials. After you confirm, your assistant puts one line in chat. Copy just that line into Guided practice.')
text(54,232,'18  |  12  |  Walnut  |  Ivory  |  UV',18,'B',teal)
block(190,'4    Preview before saving','Choose Preview. Does the frame match what you asked for? Change anything you like. Choose Save design when ready. Look for Review for job. If copying is awkward, use Design a frame instead.')
text(42,75,'Say “wrap up” for a draft, or “stop” to finish immediately.',14,'B',teal)
c.showPage()
start(2,'What felt like work?','Give your assistant one observation. There is no need to finish every round.')
block(614,'Ask your assistant to wrap up','What did your assistant get right? Where did you have to repeat yourself or reach for the mouse? Tell your assistant which step you would most like to do by voice next time.')
block(498,'Check the draft together','The assistant should separate what the operator said, what the observer saw and any suggestions. Mark skipped steps untested. Correct the wording first. Decide separately whether to keep a copy and who may see it.')
c.setStrokeColor(HexColor('#B8CFC9'));c.line(42,402,566,402)
text(42,365,'Only if you want to continue',21,'B')
block(328,'Round 2    Make a practice ticket','Choose Review for job. Your assistant has the sample details. Keep the tag and claim handy. Receive the piece in Workshop and check the materials.')
block(225,'Round 3    Catch a problem','Try failing inspection for dust under the glazing. Correct it and pass inspection. Look for Awaiting counter transfer.')
block(132,'Round 4    Return the piece','Move it to Counter. Try a wrong claim first. Simulate payment, verify the handoff separately and reopen the receipt. No real funds move.')
c.showPage();c.save()
