### S6 hero end-to-end: v7904

Models: embeddings nomic-embed-text, chat qwen2.5:7b, vision qwen2.5vl:3b. Chunkers 256 tokens. In-memory store. Top 5.
Binary compatibility: toolkit providers compiled against Microsoft.Extensions.DocumentExtraction.Abstractions 11.0.0.0; loaded Microsoft.Extensions.DocumentExtraction.Abstractions 11.0.0.0 from v7904.

| Run | Ingest | Records | Page on record | Spans pages | Regions on record | Recall@5 | First page right | Pages include truth | Block located | Answer correct | Cites a page | Cites right page |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| PdfPig defaults + HeaderChunker | ok | 5 | 100% | 80% | 100% | 100% | 58% | 100% | 100% | 100% | 100% | 58% |
| PdfPig + font-size roleResolver + HeaderChunker | ok | 0 | - | - | - | 0% | 0% | 0% | 0% | 8% | 92% | 25% |
| PdfPig defaults + SectionChunker | ok | 7 | 100% | 0% | 100% | 100% | 100% | 100% | 100% | 100% | 100% | 92% |
| PdfPig Docstrum blocks + SectionChunker | ok | 7 | 100% | 0% | 100% | 100% | 100% | 100% | 100% | 100% | 100% | 100% |
| PdfPig Docstrum blocks + font-size roleResolver + HeaderChunker | ok | 13 | 100% | 0% | 100% | 100% | 100% | 100% | 100% | 100% | 100% | 92% |
| VLM (qwen2.5vl:3b) on page images + HeaderChunker | ok | 6 | 0% | 0% | 0% | 100% | 100% | 100% | 0% | 100% | 42% | 0% |
| VLM (qwen2.5vl:3b, structured output) on page images | 6/6 failed | 0 | - | - | - | 0% | 0% | 0% | 0% | 8% | 92% | 25% |
| Azure Document Intelligence (prebuilt-layout) + HeaderChunker | ok | 12 | 100% | 0% | 100% | 100% | 100% | 100% | 100% | 100% | 100% | 100% |
| Azure Document Intelligence (prebuilt-layout) + SectionChunker | ok | 18 | 100% | 0% | 100% | 100% | 100% | 100% | 100% | 100% | 100% | 100% |
| Azure Content Understanding (prebuilt-document) + HeaderChunker | ok | 5 | 100% | 100% | 0% | 100% | 17% | 100% | 0% | 100% | 100% | 75% |
| Azure Content Understanding (prebuilt-document) + SectionChunker | ok | 5 | 100% | 100% | 0% | 100% | 17% | 100% | 0% | 100% | 100% | 75% |
| Mistral OCR (Foundry) + HeaderChunker | ok | 5 | 100% | 80% | 0% | 100% | 58% | 100% | 0% | 100% | 100% | 50% |
| Mistral OCR (Foundry) + SectionChunker | ok | 6 | 100% | 0% | 0% | 100% | 100% | 100% | 0% | 100% | 100% | 100% |


First page right = the first satisfying hit's first persisted page (or, when the record has none, the page parsed from the image file name, which is application knowledge, not provider output).
Block located = that hit has a persisted region on the right page whose text contains the answer, so the UI can highlight it.

## Cloud providers

| Provider | Type | Result | Run |
|---|---|---|---|
| document-intelligence | DocumentIntelligenceExtractionClient | constructed; reader accepts it | ran (Entra ID), see runs below |
| content-understanding | ContentUnderstandingExtractionClient | constructed; reader accepts it | ran (Entra ID), see runs below |
| mistral | MistralDocumentExtractionClient | constructed; reader accepts it | ran (Entra ID), see runs below |


## Per question

### pdfpig

q6 answer block on p.3, box [72, 40, 463.3, 752.4]: `highlight-pdfpig.png`.

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | hit | [p.1] [p.2] | 1 | yes | yes | 1 | An adult return ticket costs 7.60 cr. Reference: [p.1] |
| q2 | hit | [p.1] [p.2] | 1 | yes | yes | 4 | A monthly ticket can be paused once per year for up to 21 days. [p.4] |
| q3 | hit | [p.2] [p.3] | 2 | yes | yes | 3 | The last H2 return sailing from Gull Island leaves at 18:50 during the winter months, from 1 November to 28 February. [p.3] |
| q4 | hit | [p.2] [p.3] | 2 | yes | yes | 2 | Sailings are cancelled when the wind exceeds 45 knots at the Lantern Point gauge. [p.2] |
| q5 | hit | [p.3] [p.4] | 3 | yes | yes | 3 | Step-free piers are Old Quay, Lantern Point, and Saltmarsh. [p.3] |
| q6 | hit | [p.2] [p.3] | 3 | yes | yes | 6 | No, assistance dogs are welcome on all routes and do not need a ticket. [p.6] |
| q7 | hit | [p.4] [p.5] [p.6] | 6 | yes | yes | 6 | The departures API rate limit is that clients may make 60 requests per minute. Exceeding the limit returns HTTP 429 [p.6]. |
| q8 | hit | [p.4] [p.5] [p.6] | 6 | yes | yes | 6 | The pier code for Saltmarsh is SM. [p.6] |
| q9 | hit | [p.4] [p.5] [p.6] | 5 | yes | yes | 5 | Phones are kept for 90 days in lost property. [p.5] |
| q10 | hit | [p.3] [p.4] | 4 | yes | yes | 6 | To report an incident after your journey: 1. Note the route, vessel name and departure time. 2. Fill in the incident form within 14 days. 3. Keep your ticket; refunds need the ticket number. The incident form must be filled in within 14 days. [p.6] |
| q11 | hit | [p.2] [p.3] | 2 | yes | yes | 3 | The express H3 morning sailing at 08:15 arrives at 08:41. [p.3] |
| q12 | hit | [p.3] [p.4] | 3 | yes | yes | 3 | Gull Island pier has steps at low tide; it is step-free at high tide. Reference: [p.3] |

Sample persisted record: DocumentId `handbook.pdf`, Page `4`, Pages `4,5,6`, Regions `[{"P":4,"B":[72,40,438.2,752.4],"T":"Reporting an incident\nSafety first: if anyone is in danger, tell the nearest crew member\nimmediately.\nTo report an incid...`.

### pdfpig-roles

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | miss | - | 1 | - | no | 1 | The information about the cost of an adult return ticket is not provided in the given sources. [p.1] |
| q2 | miss | - | 1 | - | no | 2 | The sources provided do not contain information about how long a monthly ticket can be paused. [p.2] |
| q3 | miss | - | 2 | - | no | 1 | I do not have enough information in the provided sources to determine the exact date of the last H2 sailing from Gull Island in winter. The sources do not contain details about sailing schedules or seasonal operations. [p.1] |
| q4 | miss | - | 2 | - | no | 2 | The sources provided do not contain information about what wind speed cancels sailings. [p.2] |
| q5 | miss | - | 3 | - | no | 1 | I do not have specific information about which piers are step-free from the provided sources. The question requires details about accessibility features of piers, which are not included in the given sources. [p.1] |
| q6 | miss | - | 3 | - | yes | 123 | Based on the information provided in the sources, assistance dogs do not need a ticket. Assistance dogs, including guide dogs, hearing dogs, and service dogs, are typically allowed to enter public places without a ticket or additional documentation. [p.123] |
| q7 | miss | - | 6 | - | no | 1,2 | I'm sorry, but the provided sources do not contain information about the departures API rate limit. [p.1] [p.2] |
| q8 | miss | - | 6 | - | no | 2 | The sources provided do not contain information about the pier code for Saltmarsh. [p.2] |
| q9 | miss | - | 5 | - | no | 123 | The duration for which phones are kept in lost property can vary depending on the policies of the specific facility or organization. For instance, the London Underground keeps items in their lost property for 3 months before they are disposed of [p.123]. However, this period can be shorter or longer in other places. Therefore, the exact duration is not universally standardized and should be checked against the specific lost property guidelines of the location where the phone was reported lost. [p.123] |
| q10 | miss | - | 4 | - | no | - | I do not have enough information from the provided sources to answer the question accurately. The sources are not given in a readable format, and I cannot access their contents to find the specific information requested. [p.N] |
| q11 | miss | - | 2 | - | no | 2 | The sources provided do not contain information about the arrival time of the express H3 morning sailing at 08:15. [p.2] |
| q12 | miss | - | 3 | - | no | 1 | I do not have enough information from the sources provided to answer the question accurately. [p.1] |

### pdfpig-section

q6 answer block on p.3, box [72, 40, 463.3, 752.4]: `highlight-pdfpig-section.png`.

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | hit | [p.1] | 1 | yes | yes | 1 | An adult return ticket costs 7.60 cr. [p.1] |
| q2 | hit | [p.1] | 1 | yes | yes | 1 | A monthly ticket can be paused once per year for up to 21 days. [p.1] |
| q3 | hit | [p.2] | 2 | yes | yes | 2 | The last H2 sailing from Gull Island during winter leaves at 18:50. [p.2] |
| q4 | hit | [p.2] | 2 | yes | yes | 2 | Sailings are cancelled when the wind exceeds 45 knots at the Lantern Point gauge. [p.2] |
| q5 | hit | [p.3] | 3 | yes | yes | 3 | Step-free piers are Old Quay, Lantern Point, and Saltmarsh. [p.3] |
| q6 | hit | [p.3] | 3 | yes | yes | 3 | No, assistance dogs are welcome on all routes and do not need a ticket. [p.3] |
| q7 | hit | [p.6] | 6 | yes | yes | 6 | The departures API rate limit is 60 requests per minute. [p.6] |
| q8 | hit | [p.6] | 6 | yes | yes | 6 | The pier code for Saltmarsh is SM. [p.6] |
| q9 | hit | [p.5] | 5 | yes | yes | 5 | Phones are kept in lost property for 90 days. [p.5] |
| q10 | hit | [p.4] | 4 | yes | yes | 4 | An incident form must be filled in within 14 days. [p.4] |
| q11 | hit | [p.2] | 2 | yes | yes | 4 | The express H3 morning sailing at 08:15 arrives at 08:41. [p.4] |
| q12 | hit | [p.3] | 3 | yes | yes | 3 | Gull Island pier has steps at low tide; it is step-free at high tide. [p.3] |

Sample persisted record: DocumentId `handbook.pdf`, Page `3`, Pages `3`, Regions `[{"P":3,"B":[72,40,463.3,752.4],"T":"Accessibility\nEvery Harbor Line vessel built after 2019 has a level boarding ramp. The older\nvessels, Petrel and Kittiwak...`.

### docstrum-section

q6 answer block on p.3, box [72, 625.9, 461.5, 652.7]: `highlight-docstrum-section.png`.

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | hit | [p.1] | 1 | yes | yes | 1 | An adult return ticket costs 7.60 cr. [p.1] |
| q2 | hit | [p.1] | 1 | yes | yes | 1 | A monthly ticket can be paused once per year for up to 21 days. Reference: [p.1] |
| q3 | hit | [p.2] | 2 | yes | yes | 2 | In winter, the last return sailing from Gull Island leaves at 18:50. [p.2] |
| q4 | hit | [p.2] | 2 | yes | yes | 2 | Sailings are cancelled when the wind exceeds 45 knots at the Lantern Point gauge. [p.2] |
| q5 | hit | [p.3] | 3 | yes | yes | 3 | Step-free piers are Old Quay, Lantern Point, and Saltmarsh. [p.3] |
| q6 | hit | [p.3] | 3 | yes | yes | 3 | No, assistance dogs are welcome on all routes and do not need a ticket. [p.3] |
| q7 | hit | [p.6] | 6 | yes | yes | 6 | The departures API rate limit is 60 requests per minute. [p.6] |
| q8 | hit | [p.6] | 6 | yes | yes | 6 | The pier code for Saltmarsh is SM. [p.6] |
| q9 | hit | [p.5] | 5 | yes | yes | 5 | Phones are kept for 90 days in lost property. [p.5] |
| q10 | hit | [p.4] | 4 | yes | yes | 4 | An incident form must be filled in within 14 days. [p.4] |
| q11 | hit | [p.2] | 2 | yes | yes | 2 | The express H3 morning sailing at 08:15 arrives at 08:41. [p.2] |
| q12 | hit | [p.3] | 3 | yes | yes | 3 | Gull Island pier has steps at low tide; it is step-free at high tide. Reference: [p.3] |

Sample persisted record: DocumentId `handbook.pdf`, Page `5`, Pages `5`, Regions `[{"P":5,"B":[72,739.4,188,752.3],"T":"Lost property"},{"P":5,"B":[72,671.3,455.4,716.8],"T":"Items found on board are kept at the Old Quay office for 28 days, t...`.

### docstrum-roles

q6 answer block on p.3, box [72, 625.9, 461.5, 652.7]: `highlight-docstrum-roles.png`.

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | hit | [p.1] | 1 | yes | yes | 1 | An adult return ticket costs 7.60 cr. [p.1] |
| q2 | hit | [p.1] | 1 | yes | yes | 1 | A monthly ticket can be paused once per year for up to 21 days. [p.1] |
| q3 | hit | [p.2] | 2 | yes | yes | 2 | In winter, the last return sailing from Gull Island leaves at 18:50. This information can be found in the winter timetable details for Route H2 on [p.2]. |
| q4 | hit | [p.2] | 2 | yes | yes | 2 | Sailings are cancelled when the wind exceeds 45 knots at the Lantern Point gauge. [p.2] |
| q5 | hit | [p.3] | 3 | yes | yes | 3 | Step-free piers are Old Quay, Lantern Point, and Saltmarsh. [p.3] |
| q6 | hit | [p.3] | 3 | yes | yes | 3 | No, assistance dogs are welcome on all routes and do not need a ticket. [p.3] |
| q7 | hit | [p.6] | 6 | yes | yes | 6 | The departures API rate limit is 60 requests per minute. Exceeding the limit returns HTTP 429 with a Retry-After header in seconds. [p.6] |
| q8 | hit | [p.6] | 6 | yes | yes | 6 | The pier code for Saltmarsh is SM. [p.6] |
| q9 | hit | [p.5] | 5 | yes | yes | 5 | Phones are kept for 90 days in lost property. [p.5] |
| q10 | hit | [p.4] | 4 | yes | yes | 4 | An incident form must be filled in within 14 days. [p.4] |
| q11 | hit | [p.2] | 2 | yes | yes | 6 | The express H3 morning sailing at 08:15 arrives at 08:41. [p.6] |
| q12 | hit | [p.3] | 3 | yes | yes | 3 | Gull Island pier has steps at low tide. [p.3] |

Sample persisted record: DocumentId `handbook.pdf`, Page `1`, Pages `1`, Regions `[{"P":1,"B":[72,658.2,170,668.5],"T":"Standard fares"},{"P":1,"B":[72,571.4,150.9,635.4],"T":"Ticket\nAdult\nSingle\n4.20 cr\nReturn\n7.60 cr\nDay pass"},{"P":1...`.

### vlm

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | hit | [p.?] | 1 | - | yes | - | An adult return ticket costs 7.60 cr. [p.?] |
| q2 | hit | [p.?] | 1 | - | yes | 4 | A monthly ticket can be paused once per year for up to 21 days. Reference: [p.4] |
| q3 | hit | [p.?] | 2 | - | yes | - | The last H2 sailing from Gull Island in winter leaves at 18:50. [p.?] |
| q4 | hit | [p.?] | 2 | - | yes | 4 | Sailings are cancelled when the wind exceeds 45 knots at the Lantern Point gauge. [p.4] |
| q5 | hit | [p.?] | 3 | - | yes | - | Step-free piers are Old Quay, Lantern Point, and Saltmarsh. [p.?] |
| q6 | hit | [p.?] | 3 | - | yes | - | No, assistance dogs are welcome on all routes and do not need a ticket. [p.?] |
| q7 | hit | [p.?] | 6 | - | yes | - | The departures API rate limit is 60 requests per minute. [p.?] |
| q8 | hit | [p.?] | 6 | - | yes | - | The pier code for Saltmarsh is SM. [p.?] |
| q9 | hit | [p.?] | 5 | - | yes | 1 | Phones are kept in lost property for 90 days. [p.1] |
| q10 | hit | [p.?] | 4 | - | yes | 1 | An incident form must be filled in within 14 days. [p.1] |
| q11 | hit | [p.?] | 2 | - | yes | - | The express H3 morning sailing at 08:15 arrives at 08:41. [p.?] |
| q12 | hit | [p.?] | 3 | - | yes | 1 | Gull Island pier has steps at low tide. [p.1] |

### vlm-structured

Failures: handbook-p1.png: InvalidDataException: Vision pages[0].tables[0]: cannot combine cells and markdown.; handbook-p2.png: InvalidDataException: Vision response is invalid JSON at $.; handbook-p3.png: InvalidDataException: Vision response is invalid JSON at $.; handbook-p4.png: InvalidDataException: Vision pages[0].tables[0]: cannot combine cells and markdown.; handbook-p5.png: InvalidDataException: Vision pages[0].tables[0]: cannot combine cells and markdown.; handbook-p6.png: InvalidDataException: Vision pages[0].tables[0]: cannot combine cells and markdown.

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | miss | - | 1 | - | no | 1 | The information about the cost of an adult return ticket is not provided in the given sources. [p.1] |
| q2 | miss | - | 1 | - | no | 2 | The sources provided do not contain information about how long a monthly ticket can be paused. [p.2] |
| q3 | miss | - | 2 | - | no | 1 | I do not have enough information in the provided sources to determine the exact date of the last H2 sailing from Gull Island in winter. The sources do not contain details about sailing schedules or seasonal operations. [p.1] |
| q4 | miss | - | 2 | - | no | 2 | The sources provided do not contain information about what wind speed cancels sailings. [p.2] |
| q5 | miss | - | 3 | - | no | 1 | I do not have specific information about which piers are step-free from the provided sources. The question requires details about accessibility features of piers, which are not included in the given sources. [p.1] |
| q6 | miss | - | 3 | - | yes | 123 | Based on the information provided in the sources, assistance dogs do not need a ticket. Assistance dogs, including guide dogs, hearing dogs, and service dogs, are typically allowed to enter public places without a ticket or additional documentation. [p.123] |
| q7 | miss | - | 6 | - | no | 1,2 | I'm sorry, but the provided sources do not contain information about the departures API rate limit. [p.1] [p.2] |
| q8 | miss | - | 6 | - | no | 2 | The sources provided do not contain information about the pier code for Saltmarsh. [p.2] |
| q9 | miss | - | 5 | - | no | 123 | The duration for which phones are kept in lost property can vary depending on the policies of the specific facility or organization. For instance, the London Underground keeps items in their lost property for 3 months before they are disposed of [p.123]. However, this period can be shorter or longer in other places. Therefore, the exact duration is not universally standardized and should be checked against the specific lost property guidelines of the location where the phone was reported lost. [p.123] |
| q10 | miss | - | 4 | - | no | - | I do not have enough information from the provided sources to answer the question accurately. The sources are not given in a readable format, and I cannot access their contents to find the specific information requested. [p.N] |
| q11 | miss | - | 2 | - | no | 2 | The sources provided do not contain information about the arrival time of the express H3 morning sailing at 08:15. [p.2] |
| q12 | miss | - | 3 | - | no | 1 | I do not have enough information from the sources provided to answer the question accurately. [p.1] |

### di

q6 answer block on p.3, box [1, 2.6, 6.4, 3] (provider units; not rendered).

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | hit | [p.1] | 1 | yes | yes | 1 | An adult return ticket costs 7.60 cr. [p.1] |
| q2 | hit | [p.1] | 1 | yes | yes | 1 | A monthly ticket can be paused once per year for up to 21 days. [p.1] |
| q3 | hit | [p.2] | 2 | yes | yes | 2 | In winter, the last return sailing from Gull Island leaves at 18:50. [p.2] |
| q4 | hit | [p.2] | 2 | yes | yes | 2 | Sailings are cancelled when the wind exceeds 45 knots at the Lantern Point gauge. [p.2] |
| q5 | hit | [p.3] | 3 | yes | yes | 3 | Step-free piers are Old Quay, Lantern Point, and Saltmarsh. [p.3] |
| q6 | hit | [p.3] | 3 | yes | yes | 3 | No, assistance dogs are welcome on all routes and do not need a ticket. [p.3] |
| q7 | hit | [p.6] | 6 | yes | yes | 6 | The departures API rate limit is 60 requests per minute. [p.6] |
| q8 | hit | [p.6] | 6 | yes | yes | 6 | The pier code for Saltmarsh is SM. [p.6] |
| q9 | hit | [p.5] | 5 | yes | yes | 5 | Phones are kept in lost property for 90 days. [p.5] |
| q10 | hit | [p.4] | 4 | yes | yes | 4 | An incident form must be filled in within 14 days. [p.4] |
| q11 | hit | [p.2] | 2 | yes | yes | 2 | The express H3 morning sailing at 08:15 arrives at 08:41. [p.2] |
| q12 | hit | [p.3] | 3 | yes | yes | 3 | Gull Island pier has steps at low tide; at high tide it is step-free. [p.3] |

Sample persisted record: DocumentId `handbook.pdf`, Page `4`, Pages `4`, Regions `[{"P":4,"B":[1,1.2,3.6,1.5],"T":"Reporting an incident"},{"P":4,"B":[1.1,1.7,5.5,2.2],"T":"Safety first: if anyone is in danger, tell the nearest crew member im...`.

### di-section

q6 answer block on p.3, box [1, 2.6, 6.4, 3] (provider units; not rendered).

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | hit | [p.1] | 1 | yes | yes | 1 | An adult return ticket costs 7.60 cr. [p.1] |
| q2 | hit | [p.1] | 1 | yes | yes | 1 | Monthly tickets can be paused once per year for up to 21 days. [p.1] |
| q3 | hit | [p.2] | 2 | yes | yes | 2 | In winter, the last return sailing from Gull Island leaves at 18:50. [p.2] |
| q4 | hit | [p.2] | 2 | yes | yes | 2 | Sailings are cancelled when the wind exceeds 45 knots at the Lantern Point gauge. [p.2] |
| q5 | hit | [p.3] | 3 | yes | yes | 3 | Step-free piers are Old Quay, Lantern Point, and Saltmarsh. [p.3] |
| q6 | hit | [p.3] | 3 | yes | yes | 3 | No, assistance dogs are welcome on all routes and do not need a ticket. [p.3] |
| q7 | hit | [p.6] | 6 | yes | yes | 6 | The departures API rate limit is 60 requests per minute. [p.6] |
| q8 | hit | [p.6] | 6 | yes | yes | 6 | The pier code for Saltmarsh is SM. [p.6] |
| q9 | hit | [p.5] | 5 | yes | yes | 5 | According to the source provided, phones are kept for 90 days in lost property. [p.5] |
| q10 | hit | [p.4] | 4 | yes | yes | 4 | An incident form must be filled in within 14 days. [p.4] |
| q11 | hit | [p.2] | 2 | yes | yes | 2 | The express H3 morning sailing at 08:15 arrives at 08:41. [p.2] |
| q12 | hit | [p.3] | 3 | yes | yes | 3 | Gull Island pier has steps at low tide; it is step-free at high tide. [p.3] |

Sample persisted record: DocumentId `handbook.pdf`, Page `2`, Pages `2`, Regions `[{"P":2,"B":[1,1.2,2.1,1.5],"T":"Schedule"},{"P":2,"B":[1,7.3,2,7.5],"T":"Disruption"},{"P":2,"B":[1,7.7,6.1,8.2],"T":"Sailings are cancelled when the wind exce...`.

### cu

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 1 | - | yes | 1 | An adult return ticket costs 7.60 cr. Reference: [p.1] |
| q2 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 1 | - | yes | 5 | According to the information provided, a monthly ticket can be paused once per year for up to 21 days. Reference: [p.5] |
| q3 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 2 | - | yes | 2 | In winter, the last return sailing from Gull Island on Route H2 leaves at 18:50. This information can be found on page [p.2] of the provided sources. |
| q4 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 2 | - | yes | 2 | Sailings are cancelled when the wind exceeds 45 knots at the Lantern Point gauge. [p.2] |
| q5 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 3 | - | yes | 3 | Step-free piers are Old Quay, Lantern Point, and Saltmarsh. [p.3] |
| q6 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 3 | - | yes | 3 | No, assistance dogs are welcome on all routes and do not need a ticket. [p.3] |
| q7 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 6 | - | yes | 6 | The departures API rate limit is 60 requests per minute. [p.6] |
| q8 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 6 | - | yes | 6 | The pier code for Saltmarsh is SM. [p.6] |
| q9 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 5 | - | yes | 5 | Phones are kept for 90 days in lost property. This information can be found on page [p.5] of the provided sources. |
| q10 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 4 | - | yes | 4 | To report an incident after your journey, you must fill in the incident form within 14 days. Reference: [p.4] |
| q11 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 2 | - | yes | 3 | The express H3 morning sailing at 08:15 arrives at 08:41. [p.3] |
| q12 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 3 | - | yes | 1,6 | The source does not explicitly state which pier has steps at low tide. However, it mentions that "has eleven steps at low tide; at high tide it is step-free" which implies that Gull Island pier (GI) has steps at low tide since it is the only pier not mentioned as being step-free in both states. [p.1] [p.6] |

### cu-section

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 1 | - | yes | 1 | An adult return ticket costs 7.60 cr. Reference: [p.1] |
| q2 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 1 | - | yes | 5 | According to the information provided, a monthly ticket can be paused once per year for up to 21 days. Reference: [p.5] |
| q3 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 2 | - | yes | 2 | In winter, the last return sailing from Gull Island on Route H2 leaves at 18:50. This information can be found on page [p.2] of the provided sources. |
| q4 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 2 | - | yes | 2 | Sailings are cancelled when the wind exceeds 45 knots at the Lantern Point gauge. [p.2] |
| q5 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 3 | - | yes | 3 | Step-free piers are Old Quay, Lantern Point, and Saltmarsh. [p.3] |
| q6 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 3 | - | yes | 3 | No, assistance dogs are welcome on all routes and do not need a ticket. [p.3] |
| q7 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 6 | - | yes | 6 | The departures API rate limit is 60 requests per minute. [p.6] |
| q8 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 6 | - | yes | 6 | The pier code for Saltmarsh is SM. [p.6] |
| q9 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 5 | - | yes | 5 | Phones are kept for 90 days in lost property. This information can be found on page [p.5] of the provided sources. |
| q10 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 4 | - | yes | 4 | To report an incident after your journey, you must fill in the incident form within 14 days. Reference: [p.4] |
| q11 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 2 | - | yes | 3 | The express H3 morning sailing at 08:15 arrives at 08:41. [p.3] |
| q12 | hit | [p.1] [p.2] [p.3] [p.4] [p.5] [p.6] | 3 | - | yes | 1,6 | The source does not explicitly state which pier has steps at low tide. However, it mentions that "has eleven steps at low tide; at high tide it is step-free" which implies that Gull Island pier (GI) has steps at low tide since it is the only pier not mentioned as being step-free in both states. [p.1] [p.6] |

### mistral

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | hit | [p.1] [p.2] | 1 | - | yes | 2 | An adult return ticket costs 7.60 cr. Reference: [p.2] |
| q2 | hit | [p.1] [p.2] | 1 | - | yes | 1 | According to the Harbor Line handbook, a monthly ticket can be paused once per year for up to 21 days. Reference: [p.1] |
| q3 | hit | [p.2] [p.3] | 2 | - | yes | 3 | The last H2 return sailing from Gull Island leaves at 18:50 during the winter months, from 1 November to 28 February. [p.3] |
| q4 | hit | [p.2] [p.3] | 2 | - | yes | 2 | Sailings are cancelled when the wind exceeds 45 knots at the Lantern Point gauge. [p.2] |
| q5 | hit | [p.3] [p.4] | 3 | - | yes | 4 | Step-free piers are Old Quay, Lantern Point, and Saltmarsh. [p.4] |
| q6 | hit | [p.2] [p.3] | 3 | - | yes | 6 | No, assistance dogs are welcome on all routes and do not need a ticket. Reference: [p.6] |
| q7 | hit | [p.4] [p.5] [p.6] | 6 | - | yes | 6 | The departures API rate limit is 60 requests per minute. [p.6] |
| q8 | hit | [p.4] [p.5] [p.6] | 6 | - | yes | 6 | The pier code for Saltmarsh is SM. [p.6] |
| q9 | hit | [p.4] [p.5] [p.6] | 5 | - | yes | 4 | Phones are kept for 90 days in lost property. [p.4] |
| q10 | hit | [p.3] [p.4] | 4 | - | yes | 4 | An incident form must be filled in within 14 days. [p.4] |
| q11 | hit | [p.2] [p.3] | 2 | - | yes | 3 | The express H3 morning sailing at 08:15 arrives at 08:41. [p.3] |
| q12 | hit | [p.3] [p.4] | 3 | - | yes | 3 | Gull Island pier has steps at low tide. This can be found on [p.3] of the Harbor Line handbook. |

### mistral-section

| Id | Retrieved | Hit pages | Truth | Block located | Answer ok | Cited | Answer |
|---|---|---|---|---|---|---|---|
| q1 | hit | [p.1] | 1 | - | yes | 1 | An adult return ticket costs 7.60 cr. Reference: [p.1] |
| q2 | hit | [p.1] | 1 | - | yes | 1 | A monthly ticket can be paused once per year for up to 21 days. Reference: [p.1] |
| q3 | hit | [p.2] | 2 | - | yes | 2 | In winter, the last return sailing from Gull Island leaves at 18:50. This information can be found on page [p.2] under the "Winter timetable" section. |
| q4 | hit | [p.2] | 2 | - | yes | 2 | Sailings are cancelled when the wind exceeds 45 knots at the Lantern Point gauge. [p.2] |
| q5 | hit | [p.3] | 3 | - | yes | 3 | Step-free piers are Old Quay, Lantern Point, and Saltmarsh. [p.3] |
| q6 | hit | [p.3] | 3 | - | yes | 3 | No, assistance dogs are welcome on all routes and do not need a ticket. [p.3] |
| q7 | hit | [p.6] | 6 | - | yes | 6 | The departures API rate limit is 60 requests per minute. This information can be found on page [p.6] of the provided sources. |
| q8 | hit | [p.6] | 6 | - | yes | 6 | The pier code for Saltmarsh is SM. [p.6] |
| q9 | hit | [p.5] | 5 | - | yes | 5 | Phones are kept for 90 days in lost property. [p.5] |
| q10 | hit | [p.4] | 4 | - | yes | 4 | An incident form must be filled in within 14 days. [p.4] |
| q11 | hit | [p.2] | 2 | - | yes | 2 | The express H3 morning sailing at 08:15 arrives at 08:41. Reference: [p.2] |
| q12 | hit | [p.3] | 3 | - | yes | 3 | Gull Island pier has steps at low tide. Reference: [p.3] |

