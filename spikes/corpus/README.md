# Spike corpus

Small, synthetic corpus written for these spikes. Everything here is original and dedicated to the public domain (CC0 1.0).
The content describes a fictional ferry operator, "Harbor Line", so answers cannot come from a model's pretraining.

| File | Exercises |
|---|---|
| docs/fares.md | tables, nested lists |
| docs/schedule.md | deep headers, a wide table |
| docs/accessibility.md | long prose (chunk boundaries), an image reference |
| docs/api.md | fenced code, inline code |
| docs/lost-property.md | short doc (single chunk) |
| docs/incidents.md | numbered lists, block quotes, links |
| images/route-map.png | generated image for S3 (text rendered into pixels) |
| images/pier-facilities.png | generated table image for S3; its facts appear nowhere in docs/ (figure-only answers) |
| pdf/handbook.pdf | generated for S6 by s6-hero/make-handbook.cs: the 6 docs as a native-text PDF, one per A4 page |
| pdf/handbook-p1..6.png | the same pages rendered as images, for vision providers |
| pdf/handbook-pages.json | ground truth: page -> doc and text |
| golden.jsonl | question, expected doc, required phrases |