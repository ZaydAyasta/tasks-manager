export function projectViewLocation(projectId, tab, query = {}) {
  return {
    path: `/projects/${projectId}`,
    query: { ...query, tab: tab === 'board' ? undefined : tab }
  }
}
