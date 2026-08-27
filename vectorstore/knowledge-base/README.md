# CRAB synthetic demo knowledge base

This directory contains the deliberately synthetic knowledge pack used by
CRAB's RAG path. Every document is labeled:

> Synthetic demo knowledge for CRAB — not real Bank A policy.

The documents are internally consistent with the synthetic CRM data. They are
not real products, policies, regulations, underwriting rules, or customer
advice.

`manifest.json` is the source-of-truth for document metadata. Paths are
relative to this directory. The current pack contains eight documents: product
guidance for insurance protection, SME business protection, and term-deposit
renewal; plus guidance for insurance suitability, RM consultation, savings and
goals, lending consultation, and campaign/customer communication.

The Knowledge Center and RAG ingestion both consume this manifest. Keep source
keys, category/product metadata, and document text aligned; do not duplicate
the catalog in application code.

Do not place real customer data or real Bank A material here.
