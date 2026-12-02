### S9 reading: v7904

Providers from CommunityToolkit/AI#102 head (main + #102). MEDI v7904. Chunkers 256 tokens (o200k). Recall = share of the page's ground-truth tokens (same tokenizer as the samples harness).

| Provider | Page | A loop | E GetText | S SectionChunker | H HeaderChunker | S hash | Images / with OCR / with OCR+alt | OCR truth tokens lost in chunks | Containers / sources | Source text vs chunk (all / leaves) |
|---|---|---|---|---|---|---|---|---|---|---|
| pdfpig | charts__Web_version__E-Government_Survey | 1.00 | - | 1.00 | 1.00 | 887de955 | 0/0/0 | - | 6/117 | - |
| pdfpig | complex_table_headers_complex_header_003 | 0.99 | - | 0.99 (throws@256, ok@2048) | 0.99 (throws@256, ok@2048) | f74ed0f6 | 0/0/0 | - | 2/276 | - |
| pdfpig | complex_table_headers_complex_header_006 | 0.98 | - | 0.98 (throws@256, ok@2048) | 0.98 (throws@256, ok@2048) | 586f9616 | 0/0/0 | - | 1/44 | - |
| pdfpig | dense_tables_dense_table_002 | 0.93 | - | 0.93 | 0.93 | 64347f11 | 0/0/0 | - | 35/70 | - |
| pdfpig | financial_tables_10k-2026-08-13_page1 | 0.99 | - | 0.99 | 0.99 | 4853026f | 0/0/0 | - | 4/34 | - |
| pdfpig | forms_blank__australia--02_WA-DLA1--p2__ | 0.87 | - | 0.87 | 0.87 | 28f7e98b | 0/0/0 | - | 5/97 | - |
| pdfpig | headings_case-0001-6bba8f14b5f6 | 1.00 | - | 1.00 | 1.00 | 99a71ef2 | 0/0/0 | - | 4/25 | - |
| pdfpig | layout_annotated__02775267_p3 | 0.60 | - | 0.60 | 0.60 | f810d7df | 0/0/0 | - | 4/58 | - |
| pdfpig | tables_1_timetable__1__page2 | 0.75 | - | 0.75 | 0.75 | a017624b | 0/0/0 | - | 11/35 | - |
| pdfpig | text_text_dense__baoutou | 0.00 | - | 0.00 | 0.00 | e3b0c442 | 0/0/0 | - | 0/0 | - |
| di | charts__Web_version__E-Government_Survey | 0.06 | - | 0.29 | 0.29 | b864546a | 1/1/1 | 12/17 | 4/13 | - |
| di | complex_table_headers_complex_header_003 | 0.02 | - | 0.99 | 0.99 (throws@256, ok@2048) | 2a6e5e74 | 0/0/0 | - | 524/1294 | - |
| di | complex_table_headers_complex_header_006 | failed: InvalidOperationException | – | – | – | – | – | – | – | – |
| di | dense_tables_dense_table_002 | 0.26 | - | 0.26 (throws@256, ok@32768) | 0.26 (throws@256, ok@32768) | 109f1a71 | 0/0/0 | - | 1/1991 | - |
| di | financial_tables_10k-2026-08-13_page1 | 0.00 | - | 0.99 | 0.99 | 0b047118 | 0/0/0 | - | 80/168 | - |
| di | forms_blank__australia--02_WA-DLA1--p2__ | 0.00 | - | 0.87 | 0.87 | c20d5d2e | 3/3/0 | 0/17 | 39/105 | - |
| di | headings_case-0001-6bba8f14b5f6 | 0.04 | - | 1.00 | 0.91 | ae79f7c5 | 1/1/0 | - | 33/89 | - |
| di | layout_annotated__02775267_p3 | 0.05 | - | 0.61 | 0.61 | 0e442cf0 | 6/2/2 | 1/10 | 74/165 | - |
| di | tables_1_timetable__1__page2 | 0.02 | - | 1.00 | 1.00 | 1cf3e64b | 0/0/0 | - | 637/1323 | - |
| di | text_text_dense__baoutou | 0.07 | - | 0.97 | 0.97 | aae18f6c | 4/2/0 | 0/12 | 80/188 | - |
| cu-layout | charts__Web_version__E-Government_Survey | 0.06 | - | 0.29 | 0.29 | 44856bc4 | 1/1/1 | 12/17 | 4/13 | - |
| cu-layout | complex_table_headers_complex_header_003 | 0.02 | - | 0.99 | 0.99 | 04abd146 | 0/0/0 | - | 653/1345 | - |
| cu-layout | complex_table_headers_complex_header_006 | 0.11 | - | 0.97 (throws@256, ok@2048) | 0.97 (throws@256, ok@2048) | 30f6b895 | 0/0/0 | - | 413/859 | - |
| cu-layout | dense_tables_dense_table_002 | 0.00 | - | 0.74 | 0.74 | 21d91a1b | 0/0/0 | - | 1744/5188 | - |
| cu-layout | financial_tables_10k-2026-08-13_page1 | 0.00 | - | 0.99 | 0.99 | f63cf844 | 0/0/0 | - | 80/172 | - |
| cu-layout | forms_blank__australia--02_WA-DLA1--p2__ | 0.00 | - | 0.87 | 0.87 | a6ee273a | 0/0/0 | - | 40/133 | - |
| cu-layout | headings_case-0001-6bba8f14b5f6 | 0.22 | - | 1.00 | 0.91 | 02c46b3d | 0/0/0 | - | 28/79 | - |
| cu-layout | layout_annotated__02775267_p3 | 0.05 | - | 0.61 | 0.61 | 3b25aa39 | 6/4/4 | 1/13 | 15/67 | - |
| cu-layout | tables_1_timetable__1__page2 | 0.02 | - | 1.00 | 1.00 | 58d1f427 | 0/0/0 | - | 624/1272 | - |
| cu-layout | text_text_dense__baoutou | 0.04 | - | 0.97 | 0.97 | 786396fa | 2/1/0 | 0/37 | 77/178 | - |
| cu-document | charts__Web_version__E-Government_Survey | 1.00 | - | 1.00 | 1.00 | 55bc3d9f | 0/0/0 | - | 4/8 | - |
| cu-document | complex_table_headers_complex_header_003 | 0.98 | - | 0.98 | 0.98 | 0e31a69e | 0/0/0 | - | 20/40 | - |
| cu-document | complex_table_headers_complex_header_006 | 0.89 | - | 0.89 | 0.89 | 11c427cb | 0/0/0 | - | 17/34 | - |
| cu-document | dense_tables_dense_table_002 | 0.74 | - | 0.74 | 0.74 | cfab9c82 | 0/0/0 | - | 75/150 | - |
| cu-document | financial_tables_10k-2026-08-13_page1 | 1.00 | - | 1.00 | 1.00 | aa1264fd | 0/0/0 | - | 5/10 | - |
| cu-document | forms_blank__australia--02_WA-DLA1--p2__ | 0.87 | - | 0.87 | 0.87 | ba250dad | 0/0/0 | - | 5/10 | - |
| cu-document | headings_case-0001-6bba8f14b5f6 | 1.00 | - | 1.00 | 1.00 | 3dc57d26 | 0/0/0 | - | 4/8 | - |
| cu-document | layout_annotated__02775267_p3 | 0.61 | - | 0.61 | 0.61 | fc3afba3 | 0/0/0 | - | 5/10 | - |
| cu-document | tables_1_timetable__1__page2 | 1.00 | - | 1.00 | 1.00 | abbea22d | 0/0/0 | - | 21/42 | - |
| cu-document | text_text_dense__baoutou | 0.97 | - | 0.97 | 0.97 | 491e3ea8 | 0/0/0 | - | 9/18 | - |
| mistral | charts__Web_version__E-Government_Survey | 0.29 | - | 0.29 | 0.29 | 3fa8ec00 | 1/0/0 | - | 1/3 | - |
| mistral | complex_table_headers_complex_header_003 | 0.98 | - | 0.98 | 0.98 | b82b28fc | 0/0/0 | - | 15/30 | - |
| mistral | complex_table_headers_complex_header_006 | 0.96 | - | 0.96 | 0.96 | aea7d667 | 0/0/0 | - | 11/22 | - |
| mistral | dense_tables_dense_table_002 | 0.00 | - | 0.00 | 0.00 | 3d6275e6 | 0/0/0 | - | 1/2 | - |
| mistral | financial_tables_10k-2026-08-13_page1 | 0.99 | - | 0.99 | 0.99 | d580a44c | 0/0/0 | - | 4/8 | - |
| mistral | forms_blank__australia--02_WA-DLA1--p2__ | 0.87 | - | 0.87 | 0.87 | 01a2bb7f | 13/0/0 | - | 4/20 | - |
| mistral | headings_case-0001-6bba8f14b5f6 | 1.00 | - | 1.00 | 1.00 | a83542cf | 0/0/0 | - | 4/8 | - |
| mistral | layout_annotated__02775267_p3 | 0.60 | - | 0.60 | 0.60 | 12964780 | 5/0/0 | - | 4/13 | - |
| mistral | tables_1_timetable__1__page2 | 1.00 | - | 1.00 | 1.00 | cbe81ab5 | 0/0/0 | - | 14/28 | - |
| mistral | text_text_dense__baoutou | 0.92 | - | 0.92 | 0.92 | 376a5072 | 3/0/0 | - | 8/19 | - |


Images with recognized text (word counts only):
| Provider | Page | image.Text words | image.AlternativeText words | OCR truth tokens | missing from chunks |
|---|---|---|---|---|---|
| di | charts__Web_version__E-Government_Survey | 161 | 18 | 17 | 12 |
| di | forms_blank__australia--02_WA-DLA1--p2__ | 22 | 0 | 16 | 0 |
| di | forms_blank__australia--02_WA-DLA1--p2__ | 3 | 0 | 1 | 0 |
| di | forms_blank__australia--02_WA-DLA1--p2__ | 41 | 0 | 4 | 0 |
| di | headings_case-0001-6bba8f14b5f6 | 3 | 0 | 0 | 0 |
| di | layout_annotated__02775267_p3 | 2 | 4 | 2 | 1 |
| di | layout_annotated__02775267_p3 | 8 | 11 | 8 | 0 |
| di | text_text_dense__baoutou | 22 | 0 | 10 | 0 |
| di | text_text_dense__baoutou | 2 | 0 | 2 | 0 |
| cu-layout | charts__Web_version__E-Government_Survey | 159 | 18 | 17 | 12 |
| cu-layout | layout_annotated__02775267_p3 | 2 | 3 | 0 | 0 |
| cu-layout | layout_annotated__02775267_p3 | 4 | 4 | 4 | 0 |
| cu-layout | layout_annotated__02775267_p3 | 3 | 4 | 2 | 1 |
| cu-layout | layout_annotated__02775267_p3 | 8 | 11 | 8 | 0 |
| cu-layout | text_text_dense__baoutou | 63 | 0 | 37 | 0 |


