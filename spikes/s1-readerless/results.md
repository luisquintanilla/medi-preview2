### S1 variant `port`

### 1. Rows to documents
| docs in | succeeded | records | distinct DocumentIds | sample DocumentId |
|---|---|---|---|---|
| 20 | 20 | 60 | 20 | ticket-0011 |

### 2. Fault on ticket-0004 after 2 chunks (BatchTokenCount=1)
| results | failed | escaped to caller | later docs ingested | orphan records for failed doc | error span | error logs |
|---|---|---|---|---|---|---|
| 8 | 1 | none | 4 | 1 | True | 1 |

After re-ingesting ticket-0004 without the fault: 6 records for it (a same-size healthy doc has 6).
### 2. Fault on ticket-0004 after 2 chunks (BatchTokenCount=10000)
| results | failed | escaped to caller | later docs ingested | orphan records for failed doc | error span | error logs |
|---|---|---|---|---|---|---|
| 8 | 1 | none | 4 | 0 | True | 1 |

After re-ingesting ticket-0004 without the fault: 6 records for it (a same-size healthy doc has 6).
### 3. Chunk metadata (as enrichers add) with default `IngestionChunkVectorRecord`
| results | failed | first error |
|---|---|---|
| 2 | 2 | NotSupportedException: Metadata key 'summary' is not supported. Override SetMetadata in a derived class to handle metadata. |

### 4. Cancellation requested while ticket-0005 is processed (20 docs)
| results yielded | results with OCE | escaped to caller | docs in store | docs after cancel |
|---|---|---|---|---|
| 20 | 16 | none | 4 | 0 |

### 5. Throughput: 1000 rows, 5 ms simulated embedding latency per call
| degree of parallelism | succeeded | docs in store | records | docs/s |
|---|---|---|---|---|
| 1 | 1000 | 1000 | 1000 | 64 |
| 8 | 1000 | 1000 | 1000 | 503 |


### S1 variant `v7488`

### 1. Rows to documents
| docs in | succeeded | records | distinct DocumentIds | sample DocumentId |
|---|---|---|---|---|
| 20 | 20 | 60 | 20 | ticket-0018 |

### 2. Fault on ticket-0004 after 2 chunks (BatchTokenCount=1)
| results | failed | escaped to caller | later docs ingested | orphan records for failed doc | error span | error logs |
|---|---|---|---|---|---|---|
| 8 | 1 | none | 4 | 1 | False | 0 |

After re-ingesting ticket-0004 without the fault: 6 records for it (a same-size healthy doc has 6).
### 2. Fault on ticket-0004 after 2 chunks (BatchTokenCount=10000)
| results | failed | escaped to caller | later docs ingested | orphan records for failed doc | error span | error logs |
|---|---|---|---|---|---|---|
| 8 | 1 | none | 4 | 0 | False | 0 |

After re-ingesting ticket-0004 without the fault: 6 records for it (a same-size healthy doc has 6).
### 3. Chunk metadata (as enrichers add) with default `IngestionChunkVectorRecord`
| results | failed | first error |
|---|---|---|
| 2 | 2 | NotSupportedException: Metadata key 'summary' is not supported. Override SetMetadata in a derived class to handle metadata. |

### 4. Cancellation requested while ticket-0005 is processed (20 docs)
| results yielded | results with OCE | escaped to caller | docs in store | docs after cancel |
|---|---|---|---|---|
| 4 | 0 | OperationCanceledException | 4 | 0 |

### 5. Throughput: 1000 rows, 5 ms simulated embedding latency per call
| degree of parallelism | succeeded | docs in store | records | docs/s |
|---|---|---|---|---|
| 1 | 1000 | 1000 | 1000 | 64 |
| 8 | 1000 | 1000 | 1000 | 508 |


### S1 variant `v7454`

### 1. Rows to documents
| docs in | succeeded | records | distinct DocumentIds | sample DocumentId |
|---|---|---|---|---|
| 20 | 20 | 60 | 20 | ticket-0003 |

### 2. Fault on ticket-0004 after 2 chunks (BatchTokenCount=1)
| results | failed | escaped to caller | later docs ingested | orphan records for failed doc | error span | error logs |
|---|---|---|---|---|---|---|
| 8 | 1 | none | 4 | 1 | True | 1 |

After re-ingesting ticket-0004 without the fault: 6 records for it (a same-size healthy doc has 6).
### 2. Fault on ticket-0004 after 2 chunks (BatchTokenCount=10000)
| results | failed | escaped to caller | later docs ingested | orphan records for failed doc | error span | error logs |
|---|---|---|---|---|---|---|
| 8 | 1 | none | 4 | 0 | True | 1 |

After re-ingesting ticket-0004 without the fault: 6 records for it (a same-size healthy doc has 6).
### 3. Chunk metadata (as enrichers add) with default `IngestionChunkVectorRecord`
| results | failed | first error |
|---|---|---|
| 2 | 2 | NotSupportedException: Metadata key 'summary' is not supported. Override SetMetadata in a derived class to handle metadata. |

### 4. Cancellation requested while ticket-0005 is processed (20 docs)
| results yielded | results with OCE | escaped to caller | docs in store | docs after cancel |
|---|---|---|---|---|
| 20 | 16 | none | 4 | 0 |

### 5. Throughput: 1000 rows, 5 ms simulated embedding latency per call
| degree of parallelism | succeeded | docs in store | records | docs/s |
|---|---|---|---|---|
| 1 | 1000 | 1000 | 1000 | 64 |
| 8 | 1000 | 1000 | 1000 | 503 |


### S1 variant `v7904`

### 1. Rows to documents
| docs in | succeeded | records | distinct DocumentIds | sample DocumentId |
|---|---|---|---|---|
| 20 | 20 | 60 | 20 | ticket-0020 |

### 2. Fault on ticket-0004 after 2 chunks (BatchTokenCount=1)
| results | failed | escaped to caller | later docs ingested | orphan records for failed doc | error span | error logs |
|---|---|---|---|---|---|---|
| 8 | 1 | none | 4 | 1 | True | 1 |

After re-ingesting ticket-0004 without the fault: 6 records for it (a same-size healthy doc has 6).
### 2. Fault on ticket-0004 after 2 chunks (BatchTokenCount=10000)
| results | failed | escaped to caller | later docs ingested | orphan records for failed doc | error span | error logs |
|---|---|---|---|---|---|---|
| 8 | 1 | none | 4 | 0 | True | 1 |

After re-ingesting ticket-0004 without the fault: 6 records for it (a same-size healthy doc has 6).
### 3. Chunk metadata (as enrichers add) with default `IngestionChunkVectorRecord`
| results | failed | first error |
|---|---|---|
| 2 | 2 | NotSupportedException: Metadata key 'summary' is not supported. Override SetMetadata in a derived class to handle metadata. |

### 4. Cancellation requested while ticket-0005 is processed (20 docs)
| results yielded | results with OCE | escaped to caller | docs in store | docs after cancel |
|---|---|---|---|---|
| 4 | 0 | OperationCanceledException | 4 | 0 |

### 5. Throughput: 1000 rows, 5 ms simulated embedding latency per call
| degree of parallelism | succeeded | docs in store | records | docs/s |
|---|---|---|---|---|
| 1 | 1000 | 1000 | 1000 | 64 |
| 8 | 1000 | 1000 | 1000 | 507 |


