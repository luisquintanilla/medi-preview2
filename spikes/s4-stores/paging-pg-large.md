### S4 paging, variant `v7904`

One document of 2400 sections (one chunk each), re-ingested 4 times with every chunk changed. Three neighbor documents (10000 sections each) are re-ingested between revisions so the store interleaves writes. Expected after every revision: records for the big document = its chunk count.
| Store | Revision | Big doc chunks | Records for big doc | Orphans | Writer-style paging (top 1000): rows / distinct / missed | Same paging + OrderBy(Key): rows / distinct / missed | Neighbor docs intact |
|---|---|---|---|---|---|---|---|
| pgvector-local | 0 | 2400 | 2400 | 0 | 2400 / 1400 / 1000 | 2400 / 2400 / 0 | yes |
| pgvector-local | 1 | 2400 | 3400 | 1000 | 3400 / 1999 / 1401 | 3400 / 3400 / 0 | no |
| pgvector-local | 2 | 2400 | 3560 | 1160 | 3560 / 2384 / 1176 | 3560 / 3560 / 0 | no |
| pgvector-local | 3 | 2400 | 3400 | 1000 | 3400 / 2322 / 1078 | 3400 / 3400 / 0 | no |
| pgvector-local | 4 | 2400 | 3774 | 1374 | 3774 / 2211 / 1563 | 3774 / 3774 / 0 | no |


