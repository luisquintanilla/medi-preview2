### S3 image projection: v7904

Embeddings: nomic-embed-text. Vision: qwen2.5vl:3b. HeaderChunker, MaxTokensPerChunk=256. Cells: recall@5 / MRR@10.
P4 answerability counts the OCR metadata of a retrieved chunk as visible to the model; retrieval itself only sees the chunk text.

| Projection | Body (12) | Figure-OCR (5) | Caption (3) | Chunks | Avg tokens | > 256 |
|---|---|---|---|---|---|---|
| author | 91.7% / 0.88 | 0.0% / 0.00 | 100.0% / 0.83 | 16 | 59 | 0 |
| P0 | 91.7% / 0.92 | 60.0% / 0.37 | 100.0% / 0.78 | 16 | 67 | 0 |
| P1 | 91.7% / 0.83 | 100.0% / 0.90 | 100.0% / 0.67 | 17 | 70 | 0 |
| P2 | 91.7% / 0.92 | 100.0% / 0.63 | 100.0% / 0.83 | 16 | 65 | 0 |
| P3 | 91.7% / 0.92 | 100.0% / 0.90 | 100.0% / 0.83 | 17 | 70 | 0 |
| P4 | 91.7% / 0.92 | 100.0% / 0.90 | 100.0% / 0.78 | 16 | 67 | 0 |


## Rank of first satisfying chunk per question (- = not in results)

| Id | Bucket | author | P0 | P1 | P2 | P3 | P4 |
|---|---|---|---|---|---|---|---|
| q1 | body | 1 | 1 | 1 | 1 | 1 | 1 |
| q2 | body | - | - | - | - | - | - |
| q3 | body | 1 | 1 | 1 | 1 | 1 | 1 |
| q4 | body | 1 | 1 | 1 | 1 | 1 | 1 |
| q5 | body | 2 | 1 | 2 | 1 | 1 | 1 |
| q6 | body | 1 | 1 | 1 | 1 | 1 | 1 |
| q7 | body | 1 | 1 | 1 | 1 | 1 | 1 |
| q8 | body | 1 | 1 | 2 | 1 | 1 | 1 |
| q9 | body | 1 | 1 | 1 | 1 | 1 | 1 |
| q10 | body | 1 | 1 | 1 | 1 | 1 | 1 |
| q11 | body | 1 | 1 | 1 | 1 | 1 | 1 |
| q12 | body | 1 | 1 | 1 | 1 | 1 | 1 |
| f1 | figure | - | 3 | 1 | 3 | 1 | 1 |
| f2 | figure | - | - | 1 | 1 | 1 | 1 |
| f3 | figure | - | - | 1 | 3 | 1 | 1 |
| f4 | figure | - | 1 | 1 | 1 | 1 | 1 |
| f5 | figure | 12 | 2 | 2 | 2 | 2 | 2 |
| c1 | caption | 1 | 1 | 2 | 1 | 1 | 1 |
| c2 | caption | 1 | 1 | 1 | 1 | 1 | 1 |
| c3 | caption | 2 | 3 | 2 | 2 | 2 | 3 |


## Model outputs

### route-map.png

- Caption (direct per-image call with the enricher's prompt; ImageAlternativeTextEnricher returned nothing at BatchSize 20 and 1): Harbor Line route map: H1 to Old Quay (step-free), H2 to Lantern Point (step-free), H3 express to Saltmarsh (step-free), Gull Island (11 steps at low tide).
- OCR: Harbor Line route map Gull Island (11 steps at low tide) H2 Lantern Point (step-free) H1 Old Quay (step-free) H3 express Saltmarsh (step-free)
- OCR word recall vs rendered text: 100.0%
- Duplicate-text rate (OCR words already in accessibility.md + schedule.md): 95.5%

### pier-facilities.png

- Caption (direct per-image call with the enricher's prompt; ImageAlternativeTextEnricher returned nothing at BatchSize 20 and 1): A table showing the facilities available at different piers on the Harbor Line. Old Quay has 24 bike racks, Lantern Point has 8, Gull Island has 0, and Saltmarsh has 12. All piers have toilets, except Gull Island. Kiosks are available at Old Quay and Gull Island, but not at Lantern Point or Saltmarsh. Bike racks are free, and kiosks are open from 07:00 to 19:00.
- OCR: Harbor Line pier facilities Pier Bike racks Toilets Kiosk Old Quay 24 Yes Driftwood Cafe Lantern Point 8 Yes None Gull Island 0 No Kelp Kiosk Saltmarsh 12 No None Bike racks are free. Kiosks open 07:00 to 19:00.
- OCR word recall vs rendered text: 100.0%
- Duplicate-text rate (OCR words already in accessibility.md + schedule.md): 51.5%


