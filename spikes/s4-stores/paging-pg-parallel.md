### S4 paging, variant `v7904`

One document of 2400 sections (one chunk each), re-ingested 4 times with every chunk changed. Three small documents are re-ingested between revisions so the store interleaves writes. Expected after every revision: records for the big document = its chunk count.
| Store | Revision | Big doc chunks | Records for big doc | Orphans | Writer-style paging (top 1000): rows / distinct / missed | Neighbor docs intact |
|---|---|---|---|---|---|---|
| pgvector-local | 0 | 2400 | 2400 | 0 | 2400 / 2400 / 0 | yes |
| pgvector-local | 1 | 2400 | 2400 | 0 | 2400 / 2400 / 0 | yes |
| pgvector-local | 2 | 2400 | 2400 | 0 | 2400 / 2400 / 0 | yes |
| pgvector-local | 3 | 2400 | 2400 | 0 | 2400 / 2400 / 0 | yes |
| pgvector-local | 4 | 2400 | 2400 | 0 | 2400 / 2400 / 0 | yes |


