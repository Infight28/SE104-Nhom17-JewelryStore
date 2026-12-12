"""Kiểm tra scaffold và ảnh tách từ HTML. Không thay thế test .NET hoặc nghiệp vụ."""
from pathlib import Path
import re, json, subprocess, sys
R = Path(__file__).resolve().parents[1]
P = R / 'src/JewelryStore.Web'
assert (R / 'README.md').is_file(), 'Thiếu README.md gốc'
assert (R / 'prototype/SevenTeenJewellers_Nhom17.html').is_file(), 'Thiếu HTML gốc'
for f in ['JewelryStore.Web.csproj','Program.cs','Controllers/HomeController.cs','Views/Prototype/Index.cshtml','wwwroot/css/prototype.css','wwwroot/js/images-map.js','wwwroot/js/prototype-app.js']:
    assert (P/f).is_file(), f'Thiếu {f}'
images=list((P/'wwwroot/images').glob('*.jpg'))
assert len(images)==17, f'Phải có 17 ảnh, hiện có {len(images)}'
for f in images:
    assert f.read_bytes()[:3]==b'\xff\xd8\xff', f'Ảnh JPEG không hợp lệ: {f}'
view=(P/'Views/Prototype/Index.cshtml').read_text(encoding='utf-8')
assert 'asp-append-version="true"' in view
assert 'data:image/jpeg;base64,' not in view
assert '@@' in view, 'Chưa escape ký hiệu @ trong font URL Razor'
assert 'function renderLoginPortal' in (P/'wwwroot/js/prototype-app.js').read_text(encoding='utf-8')
assert 'href="../src/JewelryStore.Web/wwwroot/css/prototype.css"' in (R/'preview/index.html').read_text(encoding='utf-8')
print('PASS: 17 ảnh, HTML gốc, Razor, CSS, JS, README và đường dẫn preview.')
print('LƯU Ý: Chưa xác nhận .NET build hoặc thao tác Backend/Database.')
