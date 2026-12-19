// The fixtures pass the database path through an environment variable, so collections must not run in parallel
[assembly: CollectionBehavior(DisableTestParallelization = true)]
