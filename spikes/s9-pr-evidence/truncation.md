### S9 truncation: #102 ThrowOnIncompleteReply

Raw probe, MaxOutputTokens=64: finish reason stop, 115 words, 280 output tokens.
| Finish reason | ThrowOnIncompleteReply | Outcome | Detail |
|---|---|---|---|
| live | True | returned | 144 words  |
| live | False | returned | 144 words  |
| forced Length | True | InvalidDataException | 'handbook-p2.png': the model stopped with finish reason 'length', so the reply is incomplete. Increase ChatOptions.MaxOutputTokens. |
| forced Length | False | returned | 144 words  |


