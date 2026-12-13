import React, { createContext, useContext } from 'react';

const AnnotationContext = createContext<boolean>(true);

export function AnnotationProvider({
  show,
  children



}: {show: boolean;children: React.ReactNode;}) {
  return <AnnotationContext.Provider value={show}>{children}</AnnotationContext.Provider>;
}

export function useShowAnnotations(): boolean {
  return useContext(AnnotationContext);
}