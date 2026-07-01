"""
Document text-extraction microservice (Module 3).

Extracts plain text from PDF, DOCX and TXT files so the .NET backend can
store it for document preview and later Retrieval-Augmented Generation.
"""
import io

from fastapi import FastAPI, File, HTTPException, UploadFile
from pypdf import PdfReader
from docx import Document as DocxDocument

app = FastAPI(title="Document Extraction Service", version="1.0.0")


@app.get("/health")
def health():
    return {"status": "ok"}


def _extract_pdf(content: bytes) -> tuple[str, int]:
    reader = PdfReader(io.BytesIO(content))
    pages = [page.extract_text() or "" for page in reader.pages]
    return "\n\n".join(pages).strip(), len(reader.pages)


def _extract_docx(content: bytes) -> tuple[str, int]:
    document = DocxDocument(io.BytesIO(content))
    paragraphs = [p.text for p in document.paragraphs]
    return "\n".join(paragraphs).strip(), 1


def _extract_txt(content: bytes) -> tuple[str, int]:
    return content.decode("utf-8", errors="replace").strip(), 1


@app.post("/extract")
async def extract(file: UploadFile = File(...)):
    content = await file.read()
    name = (file.filename or "").lower()

    try:
        if name.endswith(".pdf"):
            text, page_count = _extract_pdf(content)
        elif name.endswith(".docx"):
            text, page_count = _extract_docx(content)
        elif name.endswith(".txt"):
            text, page_count = _extract_txt(content)
        else:
            raise HTTPException(status_code=400, detail="Unsupported file type.")
    except HTTPException:
        raise
    except Exception as exc:  # noqa: BLE001 - surface extraction errors to caller
        raise HTTPException(status_code=422, detail=f"Extraction failed: {exc}") from exc

    return {"text": text, "pageCount": page_count}
