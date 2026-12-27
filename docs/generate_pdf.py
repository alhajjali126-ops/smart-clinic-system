#!/usr/bin/env python3
"""
Script to generate PDF documentation from Markdown
Requires: pip install markdown-pdf weasyprint
Or: pip install pandoc (system) + pypandoc
"""

import os
import sys
import subprocess
from pathlib import Path

def generate_pdf_with_pandoc():
    """Generate PDF using pandoc (requires pandoc installed)"""
    docs_dir = Path(__file__).parent
    md_file = docs_dir / "MEDICAL_CLINIC_SYSTEM_DOCUMENTATION.md"
    pdf_file = docs_dir / "MedicalClinicSystem_Documentation.pdf"
    
    if not md_file.exists():
        print(f"Markdown file not found: {md_file}")
        return False
    
    try:
        # Use pandoc with Arabic font support
        cmd = [
            "pandoc",
            str(md_file),
            "-o", str(pdf_file),
            "--pdf-engine=xelatex",
            "-V", "mainfont=Arial",
            "-V", "monofont=Consolas",
            "-V", "geometry:margin=2cm",
            "-V", "lang=ar",
            "-V", "dir=rtl",
            "--toc",
            "--toc-depth=3",
            "--number-sections",
            "--metadata", "title=نظام إدارة العيادة الطبية - Medical Clinic Management System"
        ]
        
        result = subprocess.run(cmd, capture_output=True, text=True, timeout=120)
        
        if result.returncode == 0:
            print(f"✅ PDF generated successfully: {pdf_file}")
            print(f"📄 File size: {pdf_file.stat().st_size / 1024:.1f} KB")
            return True
        else:
            print(f"❌ Pandoc failed: {result.stderr}")
            return False
            
    except FileNotFoundError:
        print("❌ Pandoc not found. Please install pandoc first.")
        print("   Windows: choco install pandoc")
        print("   Or download from: https://pandoc.org/installing.html")
        return False
    except subprocess.TimeoutExpired:
        print("❌ Pandoc timed out")
        return False
    except Exception as e:
        print(f"❌ Error: {e}")
        return False

def generate_pdf_with_markdown_pdf():
    """Generate PDF using markdown-pdf (Node.js based)"""
    docs_dir = Path(__file__).parent
    md_file = docs_dir / "MEDICAL_CLINIC_SYSTEM_DOCUMENTATION.md"
    pdf_file = docs_dir / "MedicalClinicSystem_Documentation.pdf"
    
    if not md_file.exists():
        print(f"Markdown file not found: {md_file}")
        return False
    
    try:
        cmd = [
            "npx", "markdown-pdf",
            str(md_file),
            "-o", str(pdf_file)
        ]
        
        result = subprocess.run(cmd, capture_output=True, text=True, timeout=120)
        
        if result.returncode == 0:
            print(f"✅ PDF generated successfully: {pdf_file}")
            return True
        else:
            print(f"❌ markdown-pdf failed: {result.stderr}")
            return False
            
    except FileNotFoundError:
        print("❌ Node.js/npm not found or markdown-pdf not installed")
        print("   Install: npm install -g markdown-pdf")
        return False
    except Exception as e:
        print(f"❌ Error: {e}")
        return False

def generate_pdf_with_weasyprint():
    """Generate PDF using weasyprint (Python)"""
    docs_dir = Path(__file__).parent
    md_file = docs_dir / "MEDICAL_CLINIC_SYSTEM_DOCUMENTATION.md"
    pdf_file = docs_dir / "MedicalClinicSystem_Documentation.pdf"
    
    if not md_file.exists():
        print(f"Markdown file not found: {md_file}")
        return False
    
    try:
        import markdown
        from weasyprint import HTML, CSS
        from weasyprint.text.fonts import FontConfiguration
        
        # Read markdown and convert to HTML
        with open(md_file, 'r', encoding='utf-8') as f:
            md_content = f.read()
        
        # Convert markdown to HTML with extensions
        html_content = markdown.markdown(
            md_content,
            extensions=[
                'markdown.extensions.tables',
                'markdown.extensions.fenced_code',
                'markdown.extensions.codehilite',
                'markdown.extensions.toc',
                'markdown.extensions.meta',
                'markdown.extensions.attr_list',
                'markdown.extensions.def_list',
                'markdown.extensions.footnotes',
                'markdown.extensions.md_in_html',
            ],
            extension_configs={
                'markdown.extensions.codehilite': {
                    'css_class': 'highlight',
                    'use_pygments': True,
                },
                'markdown.extensions.toc': {
                    'permalink': True,
                }
            }
        )
        
        # Wrap in full HTML document with RTL support
        full_html = f"""
        <!DOCTYPE html>
        <html lang="ar" dir="rtl">
        <head>
            <meta charset="UTF-8">
            <title>نظام إدارة العيادة الطبية - Medical Clinic Management System</title>
            <style>
                @page {{
                    margin: 2cm;
                    @bottom-center {{
                        content: counter(page);
                        font-family: Arial;
                        font-size: 10pt;
                    }}
                }}
                
                body {{
                    font-family: 'Arial', 'Tahoma', sans-serif;
                    font-size: 11pt;
                    line-height: 1.6;
                    color: #333;
                    direction: rtl;
                }}
                
                h1, h2, h3, h4, h5, h6 {{
                    font-family: 'Arial', 'Tahoma', sans-serif;
                    color: #2c3e50;
                    margin-top: 1.5em;
                    margin-bottom: 0.5em;
                    page-break-after: avoid;
                }}
                
                h1 {{ font-size: 24pt; border-bottom: 2px solid #3498db; padding-bottom: 10px; }}
                h2 {{ font-size: 20pt; border-bottom: 1px solid #bdc3c7; padding-bottom: 5px; }}
                h3 {{ font-size: 16pt; color: #34495e; }}
                h4 {{ font-size: 14pt; color: #34495e; }}
                
                code {{
                    font-family: 'Consolas', 'Courier New', monospace;
                    background-color: #f8f9fa;
                    padding: 2px 4px;
                    border-radius: 3px;
                    font-size: 10pt;
                    direction: ltr;
                    text-align: left;
                }}
                
                pre {{
                    background-color: #2d2d2d;
                    color: #f8f8f2;
                    padding: 15px;
                    border-radius: 5px;
                    overflow-x: auto;
                    page-break-inside: avoid;
                    direction: ltr;
                    text-align: left;
                }}
                
                pre code {{
                    background: none;
                    padding: 0;
                    color: inherit;
                }}
                
                table {{
                    width: 100%;
                    border-collapse: collapse;
                    margin: 1em 0;
                    page-break-inside: avoid;
                }}
                
                th, td {{
                    border: 1px solid #bdc3c7;
                    padding: 8px 12px;
                    text-align: right;
                }}
                
                th {{
                    background-color: #3498db;
                    color: white;
                    font-weight: bold;
                }}
                
                tr:nth-child(even) {{
                    background-color: #f8f9fa;
                }}
                
                blockquote {{
                    border-right: 4px solid #3498db;
                    padding-right: 15px;
                    margin: 1em 0;
                    color: #7f8c8d;
                    font-style: italic;
                }}
                
                ul, ol {{
                    margin: 1em 0;
                    padding-right: 2em;
                }}
                
                li {{
                    margin: 0.5em 0;
                }}
                
                .toc {{
                    page-break-after: always;
                }}
                
                .toc ul {{
                    list-style: none;
                    padding: 0;
                }}
                
                .toc li {{
                    margin: 0.3em 0;
                }}
                
                .toc a {{
                    text-decoration: none;
                    color: #2c3e50;
                }}
                
                hr {{
                    border: none;
                    border-top: 1px solid #bdc3c7;
                    margin: 2em 0;
                }}
                
                .mermaid {{
                    text-align: center;
                    margin: 1em 0;
                }}
                
                @media print {{
                    .no-print {{ display: none; }}
                }}
            </style>
        </head>
        <body>
            {html_content}
        </body>
        </html>
        """
        
        # Generate PDF
        font_config = FontConfiguration()
        html_doc = HTML(string=full_html)
        css = CSS(string="", font_config=font_config)
        
        html_doc.write_pdf(str(pdf_file), stylesheets=[css], font_config=font_config)
        
        print(f"✅ PDF generated successfully: {pdf_file}")
        print(f"📄 File size: {pdf_file.stat().st_size / 1024:.1f} KB")
        return True
        
    except ImportError:
        print("❌ Required packages not installed")
        print("   Install: pip install markdown weasyprint pygments")
        return False
    except Exception as e:
        print(f"❌ Error: {e}")
        import traceback
        traceback.print_exc()
        return False

def main():
    print("=" * 60)
    print("Medical Clinic System - PDF Documentation Generator")
    print("=" * 60)
    
    # Try methods in order of preference
    methods = [
        ("Pandoc (Best for Arabic/RTL)", generate_pdf_with_pandoc),
        ("WeasyPrint (Python)", generate_pdf_with_weasyprint),
        ("markdown-pdf (Node.js)", generate_pdf_with_markdown_pdf),
    ]
    
    for name, method in methods:
        print(f"\n🔄 Trying: {name}")
        if method():
            print(f"\n✅ Success with {name}!")
            return 0
        else:
            print(f"⚠️  {name} failed, trying next method...")
    
    print("\n❌ All methods failed. Please install one of:")
    print("   1. Pandoc (recommended): https://pandoc.org/installing.html")
    print("   2. Python packages: pip install markdown weasyprint pygments")
    print("   3. Node.js package: npm install -g markdown-pdf")
    return 1

if __name__ == "__main__":
    sys.exit(main())