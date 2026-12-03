### S4 variant `port`

## Store: inmemory
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Default DocumentId is an absolute path: True (for example `<temp>\inmemory\a\schedule.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | lost-property.md |


## Store: sqlite
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Default DocumentId is an absolute path: True (for example `<temp>\sqlite\a\accessibility.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | accessibility.md |



### S4 variant `v7904`

## Store: inmemory
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Default DocumentId is an absolute path: True (for example `<temp>\inmemory\a\schedule.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | fares.md |


## Store: sqlite
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Default DocumentId is an absolute path: True (for example `<temp>\sqlite\a\accessibility.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | accessibility.md |



### S4 variant `v7904`

## Store: inmemory
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Default DocumentId is an absolute path: True (for example `<temp>\inmemory\a\schedule.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | api.md |


## Store: sqlite
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Default DocumentId is an absolute path: True (for example `<temp>\sqlite\a\accessibility.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | accessibility.md |


## Store: qdrant
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Default DocumentId is an absolute path: True (for example `<temp>\qdrant\a\accessibility.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | incidents.md |



### S4 variant `v7904`

## Store: inmemory
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Vector search with a stored chunk's text: top hit is that chunk: True; content round-trips: True.
Default DocumentId is an absolute path: True (for example `<temp>\inmemoryIngestionChunkVectorRecord\a\schedule.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | api.md |


## Store: sqlite
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Vector search with a stored chunk's text: top hit is that chunk: True; content round-trips: True.
Default DocumentId is an absolute path: True (for example `<temp>\sqliteIngestionChunkVectorRecord\a\accessibility.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | accessibility.md |


## Store: pgvector
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Vector search with a stored chunk's text: top hit is that chunk: True; content round-trips: True.
Default DocumentId is an absolute path: True (for example `<temp>\pgvectorIngestionChunkVectorRecord\a\accessibility.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | api.md |


## Store: azure-ai-search
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 12 | 0 | 0 | 0 | 0 | 0 of 0 |

First error: VectorStoreException: Call to vector store failed. -> RequestFailedException: Invalid expression: 'DocumentId' is not a filterable field. Only filterable fields can be used in filter expressions.
No records visible after ingest; stopping this store.
## Store: azure-ai-search, workaround record (DocumentId IsIndexed, Content/Embedding JsonIgnore)
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Vector search with a stored chunk's text: top hit is that chunk: True; content round-trips: True.
Default DocumentId is an absolute path: True (for example `<temp>\azure-ai-searchIndexedRecord\a\schedule.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | fares.md |



### S4 variant `v7904`

## Store: qdrant
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Vector search with a stored chunk's text: top hit is that chunk: True; content round-trips: True.
Default DocumentId is an absolute path: True (for example `<temp>\qdrantIngestionChunkVectorRecord\a\fares.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | lost-property.md |


## Store: pgvector-local
### 1. Ingest the corpus twice, nothing changed
| docs | failed | records after 1st | records after 2nd | distinct DocumentIds | keys kept | chunks re-embedded on 2nd run |
|---|---|---|---|---|---|---|
| 6 | 0 | 16 | 16 | 6 | 0 | 16 of 16 |

Vector search with a stored chunk's text: top hit is that chunk: True; content round-trips: True.
Default DocumentId is an absolute path: True (for example `<temp>\pgvector-localIngestionChunkVectorRecord\a\accessibility.md`).
### 2. Edit a document (remove an appendix) and re-ingest it
| records with appendix before edit | records with appendix after edit | records for doc | total records |
|---|---|---|---|
| 1 | 0 | 4 | 16 |

### 3. Empty a document and re-ingest it
| result | records before | records after (expected 0) |
|---|---|---|
| ArgumentException: Argument is an empty string (Parameter 'markdown') | 5 | 5 |

### 3b. Replace it with a document that has no content (an HTML comment only)
| result | records before | records after (expected 0) |
|---|---|---|
| succeeded | 5 | 5 |

### 4. Delete a source file and re-ingest the folder
| stale records after folder re-ingest | after manual purge (GetAsync by DocumentId, DeleteAsync) |
|---|---|
| 5 | 0 |

### 5. Ingest the same files from another folder
| records before | records after | distinct DocumentIds |
|---|---|---|
| 11 | 22 | 10 |

### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder
| records from folder A | records after folder B | sample DocumentId |
|---|---|---|
| 11 | 11 | accessibility.md |



