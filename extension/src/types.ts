export interface RectDto {
  x: number;
  y: number;
  width: number;
  height: number;
}

export interface InspectNode {
  id: string;
  typeName: string;
  name?: string;
  automationId?: string;
  dataContextType?: string;
  bounds?: RectDto;
  properties?: Record<string, string>;
  children: InspectNode[];
}
