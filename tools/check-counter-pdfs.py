"""Check fictional PFS_PDF output using Poppler. Pass the test output directory."""
from decimal import Decimal
from pathlib import Path
import re
import subprocess
import sys


def extract(name):
    path = Path(sys.argv[1]) / (name + ".pdf")
    info = subprocess.check_output(["pdfinfo", path], text=True)
    assert re.search(r"Pages:\s+1\b", info) and "612 x 792 pts" in info
    text = subprocess.check_output(["pdftotext", "-layout", path, "-"], text=True)
    assert not re.search(r"profit|margin|markup|purchase|cost|saved", text, re.I)
    return text


def money(text):
    return [Decimal(n) for n in re.findall(r"\$([0-9.]+)", text)]


customer = extract("Customer-estimate")
workshop = extract("Workshop-copy")
portrait = extract("Portrait")
for field in ("W-100", "N-03", "B-05", "I-01", "2 hr"):
    assert field not in customer and field in workshop
for document in (customer, workshop):
    assert "16 3/8 × 14 in" in document and "25 3/8 × 23 in" in document
assert "22 3/8 × 20 in" in workshop
assert "9 × 24 in" in portrait
charges = money(workshop)
assert len(charges) == 8 and money(customer) == [sum(charges[:-1])] == [charges[-1]]
print("Verified page sizes, dimensions, price totals and separation of sample details.")

if "--pickup" in sys.argv[2:]:
    receipt = extract("Practice-receipt")
    assert "PRACTICE ONLY" in receipt and "No money was collected" in receipt
    assert "Harbor watercolor" in receipt and "J-00001" in receipt
    for private in ("BLUE-14", "ART-00001", "Finch", "River", "W-100", "I-01", "Sky"):
        assert private not in receipt
    total, deposit, final, due = money(receipt)
    assert deposit == 100 and final > 0 and deposit + final == total and due == 0
    print("Verified practice pickup receipt, amounts and privacy.")
